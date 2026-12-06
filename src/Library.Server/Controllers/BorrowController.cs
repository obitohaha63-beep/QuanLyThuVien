using Library.Core;
using Library.Server.Data;
using Library.Server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
namespace Library.Server.Controllers;

[Authorize(Roles = Roles.Reader), Route("ReaderActions/[action]")]
public class BorrowController(IReaderService readers, IBorrowService circulation, IReservationService reservations, IReviewService reviews) : Controller
{
    private string ReaderId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    /// <summary>Submits a request to borrow an available copy from the reader website.</summary>
    [HttpPost, ValidateAntiForgeryToken, ActionName("Borrow")]
    public async Task<IActionResult> CreateRequestAsync(BorrowRequestVm request)
    {
        var bookId = request.BookId;
        try
        {
            var profileId = await readers.GetReaderProfileIdAsync(ReaderId);
            var requestResult = await circulation.SubmitBorrowRequestAsync(profileId, bookId);
            if (!requestResult.Success)
                TempData["Error"] = requestResult.Message;
            else
                TempData["Success"] = $"Đã giữ bản sao đến {requestResult.ExpiresAt:dd/MM/yyyy HH:mm}.";
        }
        catch (BusinessException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction("Details", "Catalog", new { id = bookId });
    }

    /// <summary>Adds the reader to the reservation queue for a book with no available copies.</summary>
    [HttpPost, ValidateAntiForgeryToken, ActionName("Reserve")]
    public async Task<IActionResult> ReserveAsync(int bookId)
    {
        try
        {
            var profileId = await readers.GetReaderProfileIdAsync(ReaderId);
            var result = await reservations.PlaceReservationAsync(profileId, bookId);
            if (!result.Success) TempData["Error"] = result.Message;
            else TempData["Success"] = result.Message;
        }
        catch (BusinessException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction("Details", "Catalog", new { id = bookId });
    }

    /// <summary>Renews one active loan subject to the current library policy.</summary>
    [HttpPost, ValidateAntiForgeryToken, ActionName("Renew")]
    public async Task<IActionResult> ExtendAsync(int loanId)
    {
        try
        {
            var profileId = await readers.GetReaderProfileIdAsync(ReaderId);
            var result = await circulation.RenewLoanAsync(profileId, loanId, isLibrarian: false);
            if (!result.Success) TempData["Error"] = result.Message;
            else TempData["Success"] = result.Message;
        }
        catch (BusinessException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction("Index", "MyLoans");
    }

    /// <summary>Cancels the reader's own request to borrow a copy.</summary>
    [HttpPost, ValidateAntiForgeryToken, ActionName("CancelBorrow")]
    public async Task<IActionResult> CancelRequestAsync(int id)
    {
        try { await readers.CancelBorrowRequestAsync(id, ReaderId); TempData["Success"] = "Đã hủy yêu cầu mượn."; }
        catch (BusinessException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction("Index", "MyLoans");
    }

    /// <summary>Cancels the reader's own reservation while it is still active.</summary>
    [HttpPost, ValidateAntiForgeryToken, ActionName("CancelReservation")]
    public async Task<IActionResult> CancelReservationAsync([FromQuery(Name = "id")] int reservationId)
    {
        try { await reservations.CancelReservationAsync(reservationId, ReaderId); TempData["Success"] = "Đã hủy yêu cầu đặt trước."; }
        catch (BusinessException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction("Index", "MyLoans");
    }

    /// <summary>Saves or updates one rating for a book the reader has borrowed.</summary>
    [HttpPost, ValidateAntiForgeryToken, ActionName("Review")]
    public async Task<IActionResult> SubmitReviewAsync(ReviewVm request)
    {
        try
        {
            var profileId = await readers.GetReaderProfileIdAsync(ReaderId);
            var result = await reviews.SubmitReviewAsync(profileId, request);
            if (!result.Success) TempData["Error"] = result.Message;
            else TempData["Success"] = result.Message;
        }
        catch (BusinessException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction("Details", "Catalog", new { id = request.BookId });
    }

    /// <summary>Loads the reader's borrowing history through the Web MVC sequence path.</summary>
    [HttpGet, ActionName("History")]
    public async Task<IActionResult> HistoryAsync(HistoryFilterVm filter)
    {
        if (filter.From > filter.To)
        {
            TempData["Error"] = "Ngày bắt đầu phải trước hoặc bằng ngày kết thúc.";
            return RedirectToAction("Index", "MyLoans");
        }
        var profileId = await readers.GetReaderProfileIdAsync(ReaderId);
        var history = await circulation.GetBorrowHistoryAsync(profileId, filter);
        var loans = history.Items.Select(item => new LoanDto(item.Id, item.LoanId, item.ReaderId,
            item.ReaderName, item.CopyCode, item.Title, item.BorrowedAt, item.DueDate,
            item.ReturnedAt, item.Status, item.DaysOverdue)).ToList();
        return View("~/Views/MyLoans/Index.cshtml",
            new Page<LoanDto>(loans, history.Total, history.PageNumber, history.Size));
    }
}
