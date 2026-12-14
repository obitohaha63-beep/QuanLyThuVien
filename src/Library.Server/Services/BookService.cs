using Library.Core;
using Library.Server.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
namespace Library.Server.Services;
/// <summary>Implements book search, detail, and catalog maintenance used by Web and desktop flows.</summary>
public class BookService(LibraryDbContext db) : IBookService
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
        var term = filter.Q?.Trim();
        var query = db.Books.AsNoTracking()
            .Include(book => book.BookAuthors).ThenInclude(link => link.Author)
            .Include(book => book.Category)
            .Include(book => book.Categories)
            .Include(book => book.Publisher)
            .Include(book => book.Copies)
            .Where(book => book.Active);

        if (!string.IsNullOrWhiteSpace(term))
            query = query.Where(book => book.Title.Contains(term) || book.Isbn.Contains(term)
                || book.BookAuthors.Any(link => link.Author.Name.Contains(term)));
        if (filter.Category.HasValue)
            query = query.Where(book => book.CategoryId == filter.Category.Value
                || book.Categories.Any(category => category.Id == filter.Category.Value));
        if (filter.Author.HasValue)
            query = query.Where(book => book.BookAuthors.Any(link => link.AuthorId == filter.Author.Value));
        if (filter.Publisher.HasValue)
            query = query.Where(book => book.PublisherId == filter.Publisher.Value);
        if (filter.YearFrom.HasValue)
            query = query.Where(book => book.Year >= filter.YearFrom.Value);
        if (filter.YearTo.HasValue)
            query = query.Where(book => book.Year <= filter.YearTo.Value);
        if (filter.Available)
            query = query.Where(book => book.Copies.Any(copy => copy.Status == "AVAILABLE"));

        var total = await query.CountAsync();
        var ordered = filter.Sort switch
        {
            "year" => query.OrderByDescending(book => book.Year).ThenBy(book => book.Title),
            "popular" => query.OrderByDescending(book => db.LoanItems.Count(item => item.BookCopy.BookId == book.Id))
                .ThenBy(book => book.Title),
            _ => query.OrderBy(book => book.Title)
        };
        var books = await ordered.Skip((Math.Max(1, filter.Page) - 1) * 6).Take(6).ToListAsync();
        var pageItems = books.Select(book => new BookDto(book.Id, book.Title, book.Isbn, book.Year,
            book.Description, book.ImagePath, book.CategoryId, book.Category.Name, book.PublisherId,
            book.Publisher.Name, book.BookAuthors.Select(link => link.AuthorId).ToList(),
            string.Join(", ", book.BookAuthors.Select(link => link.Author.Name)), book.Active,
            book.Copies.Count, book.Copies.Count(copy => copy.Status == "AVAILABLE"))
        { PageCount = book.PageCount, Language = book.Language }).ToList();
        var enriched = await EnrichAsync(pageItems);
        return new PagedResult<BookListVm>(enriched.Select(book => new BookListVm(book)).ToList(),
            total, Math.Max(1, filter.Page), 6);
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
        InputValidation.EnsureValid(r);
        if (r.Year > DateTime.UtcNow.Year + 1 || !LoanRules.IsRelativeBookImage(r.ImagePath)) throw new BusinessException("VALIDATION", "Năm xuất bản hoặc đường dẫn ảnh tương đối không hợp lệ.");
        var isbnExists = await db.IsbnExistsAsync(r.Isbn);
        if (isbnExists && (!id.HasValue || !await db.Books.AnyAsync(book => book.Id == id && book.Isbn == r.Isbn)))
            throw new BusinessException("ISBN_EXISTS", "Trùng mã ISBN.");
        var authors = await db.Authors.Where(x => r.AuthorIds.Contains(x.Id)).ToListAsync();
        var categoryIds = r.CategoryIds.Length > 0 ? r.CategoryIds.Distinct().ToArray() : [r.CategoryId];
        var categories = await db.Categories.Where(x => categoryIds.Contains(x.Id)).ToListAsync();
        if (categories.Count != categoryIds.Length || !await db.Publishers.AnyAsync(x => x.Id == r.PublisherId) || authors.Count != r.AuthorIds.Distinct().Count() || authors.Count == 0) throw new BusinessException("METADATA", "Chọn thể loại, nhà xuất bản và tác giả hợp lệ.");
        var book = id.HasValue ? await db.Books.Include(x => x.Authors).Include(x => x.Categories).SingleOrDefaultAsync(x => x.Id == id)
            : r is BookVm bookVm ? Book.CreateFrom(bookVm) : Book.CreateFrom(r);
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
        InputValidation.EnsureValid(new AddCopiesRequest(quantity, shelf));
        if (quantity is < 1 or > 100) throw new BusinessException("COPY_QUANTITY", "Số lượng bản sao phải từ 1 đến 100.");
        if (string.IsNullOrWhiteSpace(shelf)) throw new BusinessException("COPY_SHELF", "Nhập vị trí kệ cho bản sao.");
        if (!await db.Books.AnyAsync(x => x.Id == bookId))
            throw new BusinessException("NOT_FOUND", "Không tìm thấy đầu sách.");

        var copies = new List<BookCopy>(quantity);
        var newBarcodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var baseSequence = await db.Copies.CountAsync(copy => copy.BookId == bookId);

        for (var i = 0; i < quantity; i++)
        {
            var sequence = baseSequence + i + 1;
            var barcode = BookCopy.GenerateUniqueBarcode(bookId, sequence);

            // Retry loop to handle race conditions on unique barcode constraint
            const int maxRetries = 10;
            for (int attempt = 0; attempt < maxRetries; attempt++)
            {
                if (newBarcodes.Contains(barcode) || await db.BarcodeExistsAsync(barcode))
                {
                    barcode = BookCopy.GenerateUniqueBarcode(bookId, ++sequence);
                    continue;
                }

                newBarcodes.Add(barcode);
                copies.Add(BookCopy.Create(bookId, barcode, shelf));
                break;
            }

            if (!newBarcodes.Contains(barcode))
                throw new BusinessException("BARCODE_GENERATION_FAILED", "Không thể tạo mã vạch duy nhất sau nhiều lần thử.");
        }

        // Use retry logic for SaveChanges to handle concurrent barcode conflicts
        await SaveWithRetryAsync(copies);
        return copies;
    }

    /// <summary>Saves copies with retry logic for unique constraint violations.</summary>
    private async Task SaveWithRetryAsync(List<BookCopy> copies)
    {
        const int maxRetries = 3;
        for (int attempt = 0; attempt < maxRetries; attempt++)
        {
            try
            {
                db.Copies.AddRange(copies);
                await db.SaveChangesAsync();
                return;
            }
            catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
            {
                if (attempt == maxRetries - 1) throw;
                // Clear the tracked entities and regenerate barcodes for conflicting copies
                foreach (var copy in copies)
                    db.Entry(copy).State = EntityState.Detached;

                // Regenerate barcodes for all copies and retry
                var baseSequence = await db.Copies.CountAsync(copy => copy.BookId == copies[0].BookId);
                var newBarcodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < copies.Count; i++)
                {
                    var sequence = baseSequence + i + 1;
                    var barcode = BookCopy.GenerateUniqueBarcode(copies[i].BookId, sequence);
                    while (newBarcodes.Contains(barcode) || await db.BarcodeExistsAsync(barcode))
                        barcode = BookCopy.GenerateUniqueBarcode(copies[i].BookId, ++sequence);
                    newBarcodes.Add(barcode);
                    copies[i] = BookCopy.Create(copies[i].BookId, barcode, copies[i].Location);
                }
                await Task.Delay(50 * (attempt + 1)); // Small backoff
            }
        }
    }

    /// <summary>Checks if a DbUpdateException is caused by a unique constraint violation.</summary>
    private static bool IsUniqueConstraintViolation(DbUpdateException ex)
    {
        // SQL Server error numbers for unique constraint violation: 2601, 2627
        return ex.InnerException?.Message.Contains("UNIQUE") == true
            || ex.InnerException?.Message.Contains("duplicate") == true
            || ex.InnerException?.Message.Contains("IX_Copies_Code") == true;
    }

    /// <summary>Searches physical copies for the copy-management and barcode-selection screens.</summary>
    public async Task<PagedResult<CopyDto>> SearchCopiesAsync(int? bookId, string? query, int page)
    {
        page = Math.Max(1, page);
        var copies = db.Copies.AsNoTracking().AsQueryable();
        if (bookId.HasValue) copies = copies.Where(copy => copy.BookId == bookId.Value);
        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim();
            copies = copies.Where(copy => copy.Code.Contains(term)
                || copy.Location.Contains(term) || copy.Book.Title.Contains(term));
        }
        var total = await copies.CountAsync();
        var rows = await copies.OrderBy(copy => copy.Code).Skip((page - 1) * 20).Take(20)
            .Select(copy => new CopyDto(copy.Id, copy.BookId, copy.Code, copy.Location, copy.Status)).ToListAsync();
        return new PagedResult<CopyDto>(rows, total, page, 20);
    }

    /// <summary>Resolves scanned barcodes to copy rows for the borrowing sequence.</summary>
    public async Task<List<CopyDto>> ResolveCopiesAsync(string[] barcodes)
    {
        var codes = LoanRules.NormalizeCodes(barcodes);
        return await db.Copies.AsNoTracking().Where(copy => codes.Contains(copy.Code))
            .OrderBy(copy => copy.Code)
            .Select(copy => new CopyDto(copy.Id, copy.BookId, copy.Code, copy.Location, copy.Status)).ToListAsync();
    }

    /// <summary>Creates one physical copy with a supplied or sequence-generated barcode.</summary>
    public async Task<int> CreateCopyAsync(CopyRequest request)
    {
        InputValidation.EnsureValid(request);
        if (!await db.Books.AnyAsync(book => book.Id == request.BookId))
            throw new BusinessException("BOOK", "Đầu sách không tồn tại.");

        var sequence = await db.Copies.CountAsync(copy => copy.BookId == request.BookId) + 1;
        var barcode = string.IsNullOrWhiteSpace(request.Code)
            ? BookCopy.GenerateUniqueBarcode(request.BookId, sequence)
            : request.Code.Trim().ToUpperInvariant();

        // If user provided a custom code, check once and fail if exists
        if (!string.IsNullOrWhiteSpace(request.Code))
        {
            if (await db.BarcodeExistsAsync(barcode))
                throw new BusinessException("CODE_EXISTS", "Mã bản sao đã tồn tại, không được tái sử dụng.");
        }
        else
        {
            // For auto-generated barcodes, retry on conflict
            const int maxRetries = 10;
            for (int attempt = 0; attempt < maxRetries; attempt++)
            {
                if (!await db.BarcodeExistsAsync(barcode))
                    break;
                barcode = BookCopy.GenerateUniqueBarcode(request.BookId, ++sequence);
            }
        }

        var copy = BookCopy.Create(request.BookId, barcode, request.Location);
        db.Copies.Add(copy);

        // Retry on unique constraint violation
        const int maxSaveRetries = 3;
        for (int attempt = 0; attempt < maxSaveRetries; attempt++)
        {
            try
            {
                await db.SaveChangesAsync();
                return copy.Id;
            }
            catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
            {
                if (attempt == maxSaveRetries - 1) throw;
                db.Entry(copy).State = EntityState.Detached;
                barcode = BookCopy.GenerateUniqueBarcode(request.BookId, ++sequence);
                copy = BookCopy.Create(request.BookId, barcode, request.Location);
                db.Copies.Add(copy);
                await Task.Delay(50 * (attempt + 1));
            }
        }
        return copy.Id; // Should not reach here
    }

    /// <summary>Updates a copy's shelf and an allowed non-circulation status.</summary>
    public async Task UpdateCopyAsync(int copyId, CopyUpdate request)
    {
        InputValidation.EnsureValid(request);
        var copy = await db.Copies.FindAsync(copyId)
            ?? throw new BusinessException("NOT_FOUND", "Bản sao không tồn tại.");
        if (copy.Status is "ON_LOAN" or "ON_HOLD")
            throw new BusinessException("COPY_STATE", "Không thể sửa bản sao đang được mượn hoặc giữ.");
        copy.Location = request.Location.Trim();
        copy.Status = request.Status;
        await db.SaveChangesAsync();
    }

    /// <summary>Deletes a copy only when circulation history does not refer to it.</summary>
    public async Task DeleteCopyAsync(int copyId)
    {
        var copy = await db.Copies.SingleOrDefaultAsync(row => row.Id == copyId)
            ?? throw new BusinessException("NOT_FOUND", "Bản sao không tồn tại.");
        if (copy.Status is "ON_LOAN" or "ON_HOLD"
            || await db.LoanItems.AnyAsync(item => item.BookCopyId == copyId)
            || await db.BorrowRequests.AnyAsync(request => request.BookCopyId == copyId)
            || await db.Reservations.AnyAsync(reservation => reservation.BookCopyId == copyId))
            throw new BusinessException("COPY_HAS_HISTORY", "Không thể xóa bản sao đang mượn, đang giữ hoặc đã có lịch sử.");
        db.Copies.Remove(copy);
        await db.SaveChangesAsync();
    }

    /// <summary>Creates or renames one author, category, or publisher used by book forms.</summary>
    public async Task SaveMetadataAsync(string kind, int? id, NamedRequest request)
    {
        InputValidation.EnsureValid(request);
        var name = request.Name.Trim();
        if (name.Length == 0) throw new BusinessException("NAME", "Tên không được để trống.");
        if (await MetadataNameExistsAsync(kind, name, id))
            throw new BusinessException("METADATA_EXISTS", "Tên danh mục này đã tồn tại.");

        switch (kind)
        {
            case "authors":
            {
                var author = id.HasValue ? await db.Authors.FindAsync(id.Value) : new Author();
                if (author == null) throw MissingMetadata();
                author.Name = name;
                if (!id.HasValue) db.Authors.Add(author);
                break;
            }
            case "categories":
            {
                var category = id.HasValue ? await db.Categories.FindAsync(id.Value) : new Category();
                if (category == null) throw MissingMetadata();
                category.Name = name;
                if (!id.HasValue) db.Categories.Add(category);
                break;
            }
            case "publishers":
            {
                var publisher = id.HasValue ? await db.Publishers.FindAsync(id.Value) : new Publisher();
                if (publisher == null) throw MissingMetadata();
                publisher.Name = name;
                if (!id.HasValue) db.Publishers.Add(publisher);
                break;
            }
            default:
                throw MissingMetadata();
        }
        await db.SaveChangesAsync();
    }

    /// <summary>Deletes metadata only when no book currently references the selected row.</summary>
    public async Task DeleteMetadataAsync(string kind, int id)
    {
        switch (kind)
        {
            case "authors":
                if (await db.Books.AnyAsync(book => book.Authors.Any(author => author.Id == id)))
                    throw new BusinessException("METADATA_IN_USE", "Tác giả đang được đầu sách sử dụng.");
                db.Authors.Remove(await db.Authors.FindAsync(id) ?? throw MissingMetadata());
                break;
            case "categories":
                if (await db.Books.AnyAsync(book => book.CategoryId == id
                        || book.Categories.Any(category => category.Id == id)))
                    throw new BusinessException("METADATA_IN_USE", "Thể loại đang được đầu sách sử dụng.");
                db.Categories.Remove(await db.Categories.FindAsync(id) ?? throw MissingMetadata());
                break;
            case "publishers":
                if (await db.Books.AnyAsync(book => book.PublisherId == id))
                    throw new BusinessException("METADATA_IN_USE", "Nhà xuất bản đang được đầu sách sử dụng.");
                db.Publishers.Remove(await db.Publishers.FindAsync(id) ?? throw MissingMetadata());
                break;
            default:
                throw MissingMetadata();
        }
        await db.SaveChangesAsync();
    }

    /// <summary>Checks for a duplicate metadata name while allowing the row to retain its name.</summary>
    private Task<bool> MetadataNameExistsAsync(string kind, string name, int? id) => kind switch
    {
        "authors" => db.Authors.AnyAsync(author => author.Name == name && author.Id != id),
        "categories" => db.Categories.AnyAsync(category => category.Name == name && category.Id != id),
        "publishers" => db.Publishers.AnyAsync(publisher => publisher.Name == name && publisher.Id != id),
        _ => Task.FromResult(false)
    };

    /// <summary>Creates the consistent error returned for an unknown or deleted metadata row.</summary>
    private static BusinessException MissingMetadata() => new("NOT_FOUND", "Danh mục không tồn tại.");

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
