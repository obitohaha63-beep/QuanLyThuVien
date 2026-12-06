using Library.Core;
using Library.Server.Data;
using Library.Server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
namespace Library.Server.Controllers;

public class CatalogController(IBookService catalog, IReaderService readers, IReviewService reviews) : Controller
{
    [ActionName("Index")]
    /// <summary>Nhận bộ lọc danh mục và trả trang kết quả tìm kiếm.</summary>
    public async Task<IActionResult> IndexAsync(BookSearchVm filter)
    {
        ViewBag.Metadata = await catalog.MetadataAsync(); ViewBag.Query = filter.Q; ViewBag.Category = filter.Category;
        ViewBag.Author = filter.Author; ViewBag.Publisher = filter.Publisher; ViewBag.YearFrom = filter.YearFrom;
        ViewBag.YearTo = filter.YearTo; ViewBag.Available = filter.Available; ViewBag.Sort = filter.Sort;
        if (filter.YearFrom.HasValue && filter.YearTo.HasValue && filter.YearFrom > filter.YearTo)
            ModelState.AddModelError(nameof(filter.YearTo), "Năm bắt đầu phải nhỏ hơn hoặc bằng năm kết thúc.");
        if (!ModelState.IsValid)
            return View(new PagedResult<BookListVm>([], 0, Math.Clamp(filter.Page, 1, 100000), 6));
        return View(await catalog.SearchBooksAsync(filter));
    }

    [ActionName("Details")]
    /// <summary>Tải và hiển thị thông tin chi tiết của một đầu sách.</summary>
    public async Task<IActionResult> DetailsAsync([FromRoute(Name = "id")] int bookId)
    {
        BookDetailVm book;
        try { book = await catalog.GetBookDetailAsync(bookId); }
        catch (BusinessException) { return NotFound(); }
        var readerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        ViewBag.Reviews = await reviews.GetReviewsAsync(bookId, readerId);
        ViewBag.IsReader = User.IsInRole(Roles.Reader);
        ViewBag.ReaderId = readerId;
        return View(book);
    }

    /// <summary>Saves a review after the reader's borrowing history is verified.</summary>
    [Authorize(Roles = Roles.Reader), HttpPost, ValidateAntiForgeryToken, ActionName("Review")]
    public async Task<IActionResult> SubmitReviewAsync(ReviewVm model)
    {
        var readerId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        try
        {
            var readerProfileId = await readers.GetReaderProfileIdAsync(readerId);
            var result = await reviews.SubmitReviewAsync(readerProfileId, model);
            if (!result.Success) TempData["Error"] = result.Message;
            else TempData["Success"] = result.Message;
        }
        catch (BusinessException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction("Details", new { id = model.BookId });
    }
}
