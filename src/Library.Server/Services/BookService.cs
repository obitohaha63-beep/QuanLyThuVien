using Library.Core;
using Library.Server.Data;
using Microsoft.EntityFrameworkCore;
namespace Library.Server.Services;
/// <summary>Implements book search, detail, and catalog maintenance used by Web and desktop flows.</summary>
public class BookService(LibraryDbContext db)
{
    private static readonly System.Linq.Expressions.Expression<Func<Book, BookDto>> Project = b => new BookDto(b.Id, b.Title, b.Isbn, b.Year,
        b.Description, b.ImagePath, b.CategoryId, b.Category.Name, b.PublisherId, b.Publisher.Name,
        b.Authors.Select(a => a.Id).ToList(), string.Join(", ", b.Authors.Select(a => a.Name)), b.Active, b.Copies.Count, b.Copies.Count(c => c.Status == "AVAILABLE"))
        { PageCount = b.PageCount, Language = b.Language };
    internal async Task<Page<BookDto>> SearchAsync(string? q, int? category, int? author, bool available, int page,
        bool staff = false, int? publisher = null, int? yearFrom = null, int? yearTo = null, string? sort = null)
    {
        var result = await db.SearchBooksAsync(q, category, author, available, page, staff, publisher, yearFrom, yearTo, sort);
        return new(await EnrichAsync(result.Items), result.Total, result.PageNumber, result.Size);
    }

    /// <summary>Searches the catalog using the method name shown in the PRD sequence diagrams.</summary>
    internal Task<Page<BookDto>> SearchBooksAsync(string? q, int? category, int? author, bool available, int page,
        bool staff = false, int? publisher = null, int? yearFrom = null, int? yearTo = null, string? sort = null)
        => SearchAsync(q, category, author, available, page, staff, publisher, yearFrom, yearTo, sort);

    /// <summary>Searches the catalog from a single filter model passed by an MVC or desktop client.</summary>
    internal Task<Page<BookDto>> SearchBooksAsync(BookSearchVm filter, bool staff = false)
        => SearchAsync(filter.Q, filter.Category, filter.Author, filter.Available, filter.Page,
            staff, filter.Publisher, filter.YearFrom, filter.YearTo, filter.Sort);

    /// <summary>Searches the catalog using the exact paged contract in the PRD class diagram.</summary>
    public async Task<PagedResult<BookListVm>> SearchBooksAsync(BookSearchVm filter)
    {
        var page = await db.SearchBooksAsync(filter);
        var enriched = await EnrichAsync(page.Items.Cast<BookDto>().ToList());
        return new PagedResult<BookListVm>(enriched.Select(book => new BookListVm(book)).ToList(),
            page.Total, page.PageNumber, page.Size);
    }
    private async Task<BookDto?> GetAsync(int id, bool staff = false)
    {
        var book = await db.Books.AsNoTracking().Where(b => b.Id == id && (staff || b.Active)).Select(Project).SingleOrDefaultAsync();
        return book == null ? null : (await EnrichAsync([book])).Single();
    }

    /// <summary>Returns one public book using the detail contract in the PRD.</summary>
    public async Task<BookDetailVm> GetBookDetailAsync(int bookId)
        => (await GetAsync(bookId)) is { } book
            ? new BookDetailVm(book)
            : throw new BusinessException("NOT_FOUND", "Không tìm thấy đầu sách.");

    /// <summary>Loads category names and reader ratings after the main book query.</summary>
    private async Task<List<BookDto>> EnrichAsync(List<BookDto> books)
    {
        if (books.Count == 0) return books;
        var ids = books.Select(x => x.Id).ToArray();
        var categories = await db.Books.Where(b => ids.Contains(b.Id))
            .SelectMany(b => b.Categories.Select(c => new { BookId = b.Id, CategoryId = c.Id, c.Name })).ToListAsync();
        var ratings = await db.Reviews.Where(r => ids.Contains(r.BookId))
            .GroupBy(r => r.BookId).Select(g => new { BookId = g.Key, Average = g.Average(r => (double)r.Stars), Count = g.Count() }).ToListAsync();
        var locations = await db.Copies.Where(c => ids.Contains(c.BookId) && c.Status == "AVAILABLE")
            .Select(c => new { c.BookId, c.Location }).ToListAsync();
        return books.Select(book =>
        {
            var bookCategories = categories.Where(x => x.BookId == book.Id).ToArray();
            var rating = ratings.SingleOrDefault(x => x.BookId == book.Id);
            var shelves = locations.Where(x => x.BookId == book.Id).Select(x => x.Location).Where(x => x.Length > 0).Distinct().ToList();
            var categoryIds = bookCategories.Length == 0 ? new List<int> { book.CategoryId } : bookCategories.Select(x => x.CategoryId).ToList();
            var categoryNames = bookCategories.Length == 0 ? book.Category : string.Join(", ", bookCategories.Select(x => x.Name));
            return book with { CategoryIds = categoryIds, Categories = categoryNames,
                AverageRating = rating?.Average ?? 0, ReviewCount = rating?.Count ?? 0, AvailableLocations = shelves };
        }).ToList();
    }
    /// <summary>Tải danh sách tác giả, thể loại và nhà xuất bản cho các màn hình biên mục.</summary>
    public async Task<MetadataDto> MetadataAsync() => new(await db.Authors.OrderBy(x => x.Name).Select(x => new NamedDto(x.Id, x.Name)).ToListAsync(),
        await db.Categories.OrderBy(x => x.Name).Select(x => new NamedDto(x.Id, x.Name)).ToListAsync(), await db.Publishers.OrderBy(x => x.Name).Select(x => new NamedDto(x.Id, x.Name)).ToListAsync());
    internal async Task<int> SaveAsync(int? id, BookRequest r)
    {
        if (r.Year > DateTime.UtcNow.Year + 1 || !LoanRules.IsRelativeBookImage(r.ImagePath)) throw new BusinessException("VALIDATION", "Năm xuất bản hoặc đường dẫn ảnh tương đối không hợp lệ.");
        if (await db.IsbnExistsAsync(r.Isbn, id)) throw new BusinessException("ISBN_EXISTS", "ISBN đã tồn tại.");
        var authors = await db.Authors.Where(x => r.AuthorIds.Contains(x.Id)).ToListAsync();
        var categoryIds = r.CategoryIds.Length > 0 ? r.CategoryIds.Distinct().ToArray() : [r.CategoryId];
        var categories = await db.Categories.Where(x => categoryIds.Contains(x.Id)).ToListAsync();
        if (categories.Count != categoryIds.Length || !await db.Publishers.AnyAsync(x => x.Id == r.PublisherId) || authors.Count != r.AuthorIds.Distinct().Count() || authors.Count == 0) throw new BusinessException("METADATA", "Chọn thể loại, nhà xuất bản và tác giả hợp lệ.");
        var book = id.HasValue ? await db.Books.Include(x => x.Authors).Include(x => x.Categories).SingleOrDefaultAsync(x => x.Id == id) : Book.CreateFrom(r);
        if (book == null) throw new BusinessException("NOT_FOUND", "Không tìm thấy sách.");
        book.Title = r.Title.Trim(); book.Isbn = r.Isbn.Trim(); book.Year = r.Year; book.PageCount = r.PageCount;
        book.Language = r.Language.Trim(); book.Description = r.Description;
        book.ImagePath = r.ImagePath; book.CategoryId = categories[0].Id; book.Categories = categories;
        book.PublisherId = r.PublisherId; book.Active = r.Active; book.Authors = authors;
        if (!id.HasValue) db.Books.Add(book);
        await db.SaveChangesAsync(); return book.Id;
    }

    /// <summary>Creates a catalog entry using the operation name documented by the PRD.</summary>
    internal Task<int> AddBookAsync(BookRequest request) => SaveAsync(null, request);

    /// <summary>Creates a catalog entry from the ViewModel named by the PRD class diagram.</summary>
    public async Task<OperationResult> AddBookAsync(BookVm model)
    {
        try
        {
            var bookId = await SaveAsync(null, model);
            return OperationResult.Succeeded("Đã thêm đầu sách.") with { EntityId = bookId };
        }
        catch (BusinessException exception)
        {
            return OperationResult.Failed(exception.Code, exception.Message);
        }
    }

    /// <summary>Updates one catalog entry from the ViewModel in the PRD contract.</summary>
    public async Task<OperationResult> UpdateBookAsync(int bookId, BookVm model)
    {
        try
        {
            var savedId = await SaveAsync(bookId, model);
            return OperationResult.Succeeded("Đã cập nhật đầu sách.") with { EntityId = savedId };
        }
        catch (BusinessException exception)
        {
            return OperationResult.Failed(exception.Code, exception.Message);
        }
    }

    /// <summary>Adds a batch of physical copies, generating a unique barcode for each one.</summary>
    public async Task<List<BookCopy>> AddCopiesAsync(int bookId, int quantity, string shelf)
    {
        if (quantity is < 1 or > 100) throw new BusinessException("COPY_QUANTITY", "Số lượng bản sao phải từ 1 đến 100.");
        if (string.IsNullOrWhiteSpace(shelf)) throw new BusinessException("COPY_SHELF", "Nhập vị trí kệ cho bản sao.");
        if (!await db.Books.AnyAsync(x => x.Id == bookId))
            throw new BusinessException("NOT_FOUND", "Không tìm thấy đầu sách.");

        var copies = new List<BookCopy>(quantity);
        var newBarcodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < quantity; i++)
        {
            string barcode;
            do { barcode = BookCopy.GenerateUniqueBarcode(); }
            while (newBarcodes.Contains(barcode) || await db.BarcodeExistsAsync(barcode));

            newBarcodes.Add(barcode);
            copies.Add(new BookCopy { BookId = bookId, Code = barcode, Location = shelf.Trim(), Status = "AVAILABLE" });
        }

        db.Copies.AddRange(copies);
        await db.SaveChangesAsync();
        return copies;
    }

    /// <summary>Ngừng phục vụ đầu sách sau khi kiểm tra các bản sao và giao dịch liên quan.</summary>
    public async Task DeleteAsync(int id)
    {
        var book = await db.Books.Include(x => x.Copies).SingleOrDefaultAsync(x => x.Id == id)
            ?? throw new BusinessException("NOT_FOUND", "Không tìm thấy sách.");
        if (book.Copies.Count > 0 || await db.LoanItems.AnyAsync(x => x.BookCopy.BookId == id))
            throw new BusinessException("BOOK_HAS_HISTORY", "Không thể xóa cứng sách đã có bản sách hoặc lịch sử mượn. Hãy ẩn sách để giữ dữ liệu lịch sử.");
        db.Books.Remove(book);
        await db.SaveChangesAsync();
    }
}
