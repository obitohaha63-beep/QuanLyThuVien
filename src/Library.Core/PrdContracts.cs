using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Library.Core;

/// <summary>Result returned by operations documented in the PRD.</summary>
public sealed record OperationResult(bool Success, string? ErrorCode, string Message)
{
    /// <summary>Database identifier produced by a successful create operation, when relevant.</summary>
    public int? EntityId { get; init; }

    /// <summary>Creates a successful operation result.</summary>
    public static OperationResult Succeeded(string message = "Thao tác thành công.") => new(true, null, message);

    /// <summary>Creates a failed operation result with a stable business error code.</summary>
    public static OperationResult Failed(string code, string message) => new(false, code, message);

    /// <summary>Creates a failed result using the concise factory name shown in sequence diagrams.</summary>
    public static OperationResult Fail(string message) => new(false, null, message);

    /// <summary>Creates a failed result with its documented business-rule code and message.</summary>
    public static OperationResult Fail(string code, string message) => new(false, code, message);
}

/// <summary>Authentication details returned by the Web and Windows Forms sign-in flow.</summary>
public sealed record AuthResult(bool Success, string? UserId, string? Role, string? Token, string? ErrorCode, string Message)
{
    /// <summary>Creates a failed authentication result matching the sequence diagram contract.</summary>
    public static AuthResult Fail(string message) => new(false, null, null, null, "INVALID_CREDENTIALS", message);

    /// <summary>Creates a failed authentication result with a specific error code.</summary>
    public static AuthResult Fail(string code, string message) => new(false, null, null, null, code, message);
}

/// <summary>Fields submitted by a guest on the Web reader registration form.</summary>
public sealed record RegisterVm(
    [param: Required, MaxLength(120)] string FullName,
    [param: Required, EmailAddress, MaxLength(256)] string Email,
    [param: Required, Phone, MaxLength(30)] string PhoneNumber,
    [param: Required, MinLength(8)] string Password,
    [param: MaxLength(300)] string Address);

/// <summary>Fields submitted by a user on the Web sign-in form.</summary>
public sealed record LoginVm([param: Required] string UserName, [param: Required] string Password);

/// <summary>Reader contact and card fields displayed and edited on the Web profile.</summary>
public sealed class ProfileVm
{
    /// <summary>Reader's display name, which may also be edited on the profile screen.</summary>
    [Required, MaxLength(120)]
    public string FullName { get; set; } = "";
    /// <summary>Login email shown on the reader profile screen.</summary>
    public string Email { get; set; } = "";
    /// <summary>Reader's contact phone number.</summary>
    [Required, VietnamesePhone, MaxLength(30)]
    public string PhoneNumber { get; set; } = "";
    /// <summary>Reader's postal address.</summary>
    [MaxLength(300)]
    public string Address { get; set; } = "";
    /// <summary>Library card number assigned to the reader.</summary>
    public string CardNumber { get; set; } = "";
    /// <summary>Current card expiry date, if the card has been activated.</summary>
    public DateOnly? CardExpiresOn { get; set; }
    /// <summary>Indicates whether library staff have locked the card.</summary>
    public bool CardLocked { get; set; }
    /// <summary>Indicates whether the reader account is active.</summary>
    public bool Active { get; set; }
}

/// <summary>Reader request to borrow one book through the Web portal.</summary>
public sealed record BorrowRequestVm([param: Range(1, int.MaxValue)] int BookId);

/// <summary>Filter values used by the Web and Desktop borrowing history screens.</summary>
public sealed record HistoryFilterVm(bool Active, bool Overdue, DateOnly? From, DateOnly? To, int Page, string? Search = null);

/// <summary>Book metadata submitted by the catalog management screen.</summary>
public sealed class BookVm : BookRequest { }

/// <summary>Book data returned for a public detail page.</summary>
public sealed record BookDetailVm : BookDto
{
    /// <summary>Rehydrates the inherited book fields and detail fields from Web API JSON.</summary>
    [JsonConstructor]
    public BookDetailVm(int id, string title, string isbn, int year, string description, string imagePath,
        int categoryId, string category, int publisherId, string publisher, List<int> authorIds, string authors,
        bool active, int totalCopies, int available, int? pageCount, string language, List<int> categoryIds,
        string categories, double averageRating, int reviewCount, List<string> availableLocations)
        : base(id, title, isbn, year, description, imagePath, categoryId, category, publisherId, publisher,
            authorIds, authors, active, totalCopies, available)
    {
        PageCount = pageCount;
        Language = language;
        CategoryIds = categoryIds;
        Categories = categories;
        AverageRating = averageRating;
        ReviewCount = reviewCount;
        AvailableLocations = availableLocations;
    }

    /// <summary>Copies catalog data into the contract returned by the Web detail flow.</summary>
    public BookDetailVm(BookDto book) : base(book.Id, book.Title, book.Isbn, book.Year, book.Description,
        book.ImagePath, book.CategoryId, book.Category, book.PublisherId, book.Publisher,
        book.AuthorIds, book.Authors, book.Active, book.TotalCopies, book.Available)
    {
        PageCount = book.PageCount;
        Language = book.Language;
        CategoryIds = book.CategoryIds;
        Categories = book.Categories;
        AverageRating = book.AverageRating;
        ReviewCount = book.ReviewCount;
        AvailableLocations = book.AvailableLocations;
    }
}

/// <summary>One catalog row returned by the paged search operation.</summary>
public sealed record BookListVm : BookDto
{
    /// <summary>Rehydrates the inherited book fields and list fields from Web API JSON.</summary>
    [JsonConstructor]
    public BookListVm(int id, string title, string isbn, int year, string description, string imagePath,
        int categoryId, string category, int publisherId, string publisher, List<int> authorIds, string authors,
        bool active, int totalCopies, int available, int? pageCount, string language, List<int> categoryIds,
        string categories, double averageRating, int reviewCount, List<string> availableLocations)
        : base(id, title, isbn, year, description, imagePath, categoryId, category, publisherId, publisher,
            authorIds, authors, active, totalCopies, available)
    {
        PageCount = pageCount;
        Language = language;
        CategoryIds = categoryIds;
        Categories = categories;
        AverageRating = averageRating;
        ReviewCount = reviewCount;
        AvailableLocations = availableLocations;
    }

    /// <summary>Copies a catalog row into the contract returned by the PRD search method.</summary>
    public BookListVm(BookDto book) : base(book.Id, book.Title, book.Isbn, book.Year, book.Description,
        book.ImagePath, book.CategoryId, book.Category, book.PublisherId, book.Publisher,
        book.AuthorIds, book.Authors, book.Active, book.TotalCopies, book.Available)
    {
        PageCount = book.PageCount;
        Language = book.Language;
        CategoryIds = book.CategoryIds;
        Categories = book.Categories;
        AverageRating = book.AverageRating;
        ReviewCount = book.ReviewCount;
        AvailableLocations = book.AvailableLocations;
    }
}

/// <summary>Generic paged result named by the PRD service contracts.</summary>
public sealed record PagedResult<T>(List<T> Items, int Total, int PageNumber, int Size);

/// <summary>Reader's rating and comment submitted from a book detail page.</summary>
public sealed record ReviewVm(int BookId, [param: Range(1, 5)] int Stars, [param: MaxLength(1000)] string Comment);

/// <summary>Staff account fields submitted by the Manager screen.</summary>
public sealed record StaffVm(
    [param: Required, MaxLength(50)] string UserName,
    [param: Required, MaxLength(120)] string FullName,
    [param: Required, MinLength(8)] string Password,
    [param: Required, RegularExpression("Reader|Librarian|Manager")] string Role,
    bool Active)
{
    /// <summary>Optional email address entered in the Manager staff form.</summary>
    [OptionalEmailAddress, MaxLength(256)]
    public string Email { get; init; } = "";
    /// <summary>Optional phone number entered in the Manager staff form.</summary>
    [VietnamesePhone, MaxLength(30)]
    public string PhoneNumber { get; init; } = "";
}

/// <summary>Staff role selected by a Manager for an existing account.</summary>
public sealed record StaffRoleRequest([Required, RegularExpression("Reader|Librarian|Manager")] string Role);

/// <summary>One staff request to issue an annual reader-card fee.</summary>
public sealed record CreateFeeDto([param: NonEmptyGuid] Guid ReaderId, [param: Range(1, 10)] int Years);

/// <summary>Payment details submitted when collecting the annual reader-card fee.</summary>
public sealed record PayFeeDto([param: Range(typeof(decimal), "0.01", "100000000")] decimal AmountPaid,
    [param: Required] DateTime PaidAt);

/// <summary>Staff details submitted when creating a policy-based fine.</summary>
public sealed record FineVm([param: NonEmptyGuid] Guid ReaderId, int? LoanItemId,
    [param: Required, RegularExpression("LATE|DAMAGE|LOST")] string FineType,
    [param: Range(typeof(decimal), "0.01", "100000000")] decimal Amount);

/// <summary>Stable result of a Web request to borrow one book.</summary>
public sealed record BorrowRequestResult(int RequestId, string Status, DateTime ExpiresAt)
{
    /// <summary>Indicates whether the request passed the BR-02 and copy-availability checks.</summary>
    public bool Success { get; init; } = true;
    /// <summary>Stable failure reason returned by the Web borrow-request sequence.</summary>
    public string? ErrorCode { get; init; }
    /// <summary>Message displayed to the reader when the request is rejected.</summary>
    public string Message { get; init; } = "Yêu cầu mượn đã được ghi nhận.";

    /// <summary>Creates a rejected request result with the exact explanation for the failure branch.</summary>
    public static BorrowRequestResult Fail(string code, string message)
        => new(0, "REJECTED", DateTime.MinValue) { Success = false, ErrorCode = code, Message = message };
}

/// <summary>One row in the reader or staff borrowing-history screen.</summary>
public sealed record BorrowHistoryVm(int Id, int LoanId, string ReaderId, string ReaderName,
    string CopyCode, string Title, DateTime BorrowedAt, DateOnly DueDate, DateTime? ReturnedAt,
    string Status, int DaysOverdue)
{
    /// <summary>Stable reader-profile identifier used by staff renewal requests.</summary>
    public Guid ReaderProfileId { get; init; }
}

/// <summary>Stable result returned after a scanned copy has been returned.</summary>
public sealed record ReturnResult(string CopyBarcode, string Status, decimal FineAmount, DateTime ReturnedAt)
{
    /// <summary>Indicates whether the scanned copy belonged to an open loan.</summary>
    public bool Success { get; init; } = true;
    /// <summary>Stable result code used by the return API response.</summary>
    public string? ErrorCode { get; init; }
    /// <summary>Describes a failed return lookup for the desktop staff member.</summary>
    public string Message { get; init; } = "Đã nhận trả sách.";

    /// <summary>Builds the documented not-found result for a barcode without an open loan.</summary>
    public static ReturnResult NotFound(string message)
        => new("", "", 0, DateTime.MinValue) { Success = false, ErrorCode = "NOT_FOUND", Message = message };
}

/// <summary>Values stored on a returned copy in the circulation workflow.</summary>
public enum CopyCondition { Good, Damaged, Lost }

/// <summary>Desktop request to create a loan from selected copy and profile identifiers.</summary>
public sealed record CreateLoanDto([param: NonEmptyGuid] Guid ReaderId,
    [param: Required, MinLength(1), MaxLength(100)] List<int> CopyIds, int? RequestId);

/// <summary>Desktop request to return one copy and classify its condition.</summary>
public sealed record ReturnBookDto([param: Required, MaxLength(40)] string CopyBarcode,
    [param: EnumDataType(typeof(CopyCondition))] CopyCondition Condition);

/// <summary>Policy values entered by a Manager in the Desktop administration screen.</summary>
public sealed record PolicyVm(
    [param: Range(1, 50)] int MaxLoans, [param: Range(1, 365)] int LoanDays, bool BlockIfOverdue,
    [param: Range(0, 20)] int MaxRenewals, [param: Range(1, 365)] int RenewalDays,
    [param: Range(1, 1440)] int HoldHours, [param: Range(1, 10)] int CardYears,
    [param: Range(typeof(decimal), "0", "10000000")] decimal AnnualReaderFee,
    [param: Range(typeof(decimal), "0", "1000000")] decimal LateFinePerDay,
    [param: Range(typeof(decimal), "0", "100000000")] decimal DamagedFineRate,
    [param: Range(typeof(decimal), "0", "100000000")] decimal LostFineRate,
    [param: Range(0, 50)] int ReservationLimit)
{
    /// <summary>Current policy version identifier used by the administration screen.</summary>
    public int Id { get; init; }
    /// <summary>Creation time shown beside the policy version number.</summary>
    public DateTime CreatedAt { get; init; }
}

/// <summary>Policy values passed to the domain factory in the class diagram.</summary>
public sealed record PolicyUpdateDto(
    int MaxLoans, int LoanDays, bool BlockIfOverdue, int MaxRenewals, int RenewalDays,
    int HoldHours, int CardYears, decimal AnnualReaderFee, decimal LateFinePerDay,
    decimal DamagedFineRate, decimal LostFineRate, int ReservationLimit);

/// <summary>Statistics and report rows displayed by the Windows Forms report screen.</summary>
public sealed record StatisticsVm(DashboardDto Dashboard, List<MonthlyBorrowDto> Monthly,
    List<ReportRankDto> TopBooks, List<ReportRankDto> TopReaders, List<LoanDto> Overdue);
