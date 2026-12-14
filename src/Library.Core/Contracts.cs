using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Reflection;

namespace Library.Core;

/// <summary>Validates Vietnamese telephone numbers as ten digits, with optional +84 prefix and separators.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class VietnamesePhoneAttribute : ValidationAttribute
{
    public VietnamesePhoneAttribute() : base("Số điện thoại phải có đủ 10 chữ số Việt Nam.") { }

    public override bool IsValid(object? value)
    {
        if (value is null || string.IsNullOrWhiteSpace(value.ToString())) return true;
        var raw = value.ToString()!.Trim();
        if (raw.Any(character => !char.IsDigit(character) && !char.IsWhiteSpace(character)
            && character is not ('.' or '-' or '(' or ')' or '+'))) return false;

        var digits = new string(raw.Where(char.IsDigit).ToArray());
        if (raw.StartsWith("+84", StringComparison.Ordinal))
        {
            if (digits.Length != 11 || !digits.StartsWith("84", StringComparison.Ordinal)) return false;
            digits = "0" + digits[2..];
        }

        return digits.Length == 10 && digits[0] == '0' && digits[1] is >= '2' and <= '9';
    }
}

/// <summary>Rejects an empty identifier where the caller must select an existing domain record.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class NonEmptyGuidAttribute : ValidationAttribute
{
    public NonEmptyGuidAttribute() : base("Phải chọn một hồ sơ hợp lệ.") { }
    public override bool IsValid(object? value) => value is Guid id && id != Guid.Empty;
}

/// <summary>Validates email only when the optional contact field contains a value.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class OptionalEmailAddressAttribute : ValidationAttribute
{
    public OptionalEmailAddressAttribute() : base("Email không đúng định dạng.") { }
    public override bool IsValid(object? value)
        => string.IsNullOrWhiteSpace(value?.ToString()) || new EmailAddressAttribute().IsValid(value);
}

/// <summary>Applies data-annotation rules inside services as well as at HTTP binding boundaries.</summary>
public static class InputValidation
{
    public static void EnsureValid(object input)
    {
        if (input is BookRequest book && !LoanRules.IsRelativeBookImage(book.ImagePath))
            throw new BusinessException("VALIDATION", "Năm xuất bản hoặc đường dẫn ảnh tương đối không hợp lệ.");
        var errors = new List<ValidationResult>();
        Validator.TryValidateObject(input, new ValidationContext(input), errors, validateAllProperties: true);

        // Positional record annotations are commonly attached to constructor parameters for MVC/API binding.
        // Reapply those same rules here so direct service calls cannot bypass them.
        var constructor = input.GetType().GetConstructors()
            .OrderByDescending(candidate => candidate.GetParameters().Length).FirstOrDefault();
        if (constructor is not null)
        {
            foreach (var parameter in constructor.GetParameters())
            {
                var property = input.GetType().GetProperty(parameter.Name!, BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase);
                if (property is null) continue;
                var value = property.GetValue(input);
                var context = new ValidationContext(input) { MemberName = property.Name, DisplayName = property.Name };
                foreach (var attribute in parameter.GetCustomAttributes<ValidationAttribute>())
                {
                    var error = attribute.GetValidationResult(value, context);
                    if (error is not null) errors.Add(new ValidationResult(error.ErrorMessage, [property.Name]));
                }
            }
        }

        if (errors.Count > 0)
            throw new BusinessException("VALIDATION", string.Join(" ", errors.Select(error => error.ErrorMessage).Distinct()));
    }
}

public record Page<T>(List<T> Items, int Total, int PageNumber, int Size);
public record BookDto(int Id, string Title, string Isbn, int Year, string Description, string ImagePath,
    int CategoryId, string Category, int PublisherId, string Publisher, List<int> AuthorIds, string Authors, bool Active, int TotalCopies, int Available)
{
    public int? PageCount { get; init; }
    public string Language { get; init; } = "Tiếng Việt";
    public List<int> CategoryIds { get; init; } = [];
    public string Categories { get; init; } = "";
    public double AverageRating { get; init; }
    public int ReviewCount { get; init; }
    public List<string> AvailableLocations { get; init; } = [];
}
/// <summary>Filter values shared by the public catalog controller and BookService.</summary>
public record BookSearchVm([param: MaxLength(200)] string? Q = null,
    [param: Range(1, int.MaxValue)] int? Category = null,
    [param: Range(1, int.MaxValue)] int? Author = null,
    [param: Range(1, int.MaxValue)] int? Publisher = null,
    [param: Range(1400, 2100)] int? YearFrom = null,
    [param: Range(1400, 2100)] int? YearTo = null,
    bool Available = false, [param: RegularExpression("title|year|popular")] string? Sort = null,
    [param: Range(1, 100000)] int Page = 1);
public record CopyDto(int Id, int BookId, string Code, string Location, string Status);
public record NamedDto(int Id, string Name);
public record MetadataDto(List<NamedDto> Authors, List<NamedDto> Categories, List<NamedDto> Publishers);
public record UserDto(string Id, string UserName, string FullName, string Role, bool Active)
{
    /// <summary>GUID of the Reader or Staff profile linked to this account, when present.</summary>
    public Guid? ProfileId { get; init; }
    public string Email { get; init; } = "";
    public string PhoneNumber { get; init; } = "";
    public string Address { get; init; } = "";
    public string CardNumber { get; init; } = "";
    public DateOnly? CardExpiresOn { get; init; }
    public bool CardLocked { get; init; }
}
public record LoanDto(int Id, int LoanId, string ReaderId, string ReaderName, string CopyCode, string Title,
    DateTime BorrowedAt, DateOnly DueDate, DateTime? ReturnedAt, string Status, int DaysOverdue)
{
    /// <summary>Reader GUID used by the profile-based renewal and history flows.</summary>
    public Guid ReaderProfileId { get; init; }
}
public record LoginRequest([Required] string UserName, [Required] string Password);
public record BorrowRequest([Required] string ReaderId, [Required, MinLength(1), MaxLength(100)] string[] CopyCodes, Guid RequestKey);
/// <summary>Typed desktop borrowing request using stable domain profile IDs.</summary>
public record CreateLoanProfileRequest([param: NonEmptyGuid] Guid ReaderProfileId,
    [param: Required, MinLength(1), MaxLength(100)] int[] CopyIds, Guid RequestKey);
/// <summary>Shared filters for reader and staff borrowing-history requests.</summary>
public record BorrowHistoryFilter(bool Active, bool Overdue, DateOnly? From, DateOnly? To, int Page, string? Search = null);
/// <summary>Requested card term for a reader profile.</summary>
public record CreateAnnualFeeRequest([Range(1, 10)] int Years);
/// <summary>Identifies the reader profile when staff renews a specific loan item.</summary>
public record RenewLoanProfileRequest([param: NonEmptyGuid] Guid ReaderProfileId);
public record ReturnRequest([Required] string CopyCode)
{
    [RegularExpression("GOOD|DAMAGED|LOST")] public string Condition { get; init; } = "GOOD";
}
public record PolicyRequest([Range(1, 50)] int MaxLoans, [Range(1, 365)] int LoanDays, bool BlockIfOverdue)
{
    [Range(0, 20)] public int MaxRenewals { get; init; } = 1;
    [Range(1, 365)] public int RenewalDays { get; init; } = 7;
    [Range(1, 1440)] public int HoldHours { get; init; } = 72;
    [Range(1, 10)] public int CardYears { get; init; } = 1;
    [Range(0, 10000000)] public decimal AnnualReaderFee { get; init; } = 50000;
    [Range(0, 1000000)] public decimal LateFinePerDay { get; init; } = 1000;
    [Range(0, 100000000)] public decimal DamagedFineRate { get; init; } = 50000;
    [Range(0, 100000000)] public decimal LostFineRate { get; init; } = 200000;
    [Range(0, 50)] public int ReservationLimit { get; init; } = 3;
}
public record CopyRequest([Range(1, int.MaxValue)] int BookId, [MaxLength(40)] string? Code,
    [Required, MaxLength(80)] string Location);
public record AddCopiesRequest([Range(1, 100)] int Quantity, [Required, MaxLength(80)] string Shelf);
public record CopyUpdate([Required, MaxLength(80)] string Location,
    [Required, RegularExpression("AVAILABLE|INACTIVE|DAMAGED|LOST")] string Status);
public record NamedRequest([Required, MaxLength(120)] string Name);
public class BookRequest
{
    [Required, MaxLength(200)] public string Title { get; set; } = "";
    [Required, RegularExpression(@"^(?:ISBN(?:-1[03])?:?\s*)?(?=[0-9Xx\-]{10,17}$)(?:[0-9]{1,5}[\-\s]?){1,4}[0-9Xx]$")] public string Isbn { get; set; } = "";
    [Range(1400, 2100)] public int Year { get; set; } = 2026;
    [Range(1, 50000)] public int? PageCount { get; set; }
    [MaxLength(60)] public string Language { get; set; } = "Tiếng Việt";
    [MaxLength(4000)] public string Description { get; set; } = "";
    [Required, MaxLength(260)] public string ImagePath { get; set; } = "images/books/default.svg";
    [Range(1, int.MaxValue)] public int CategoryId { get; set; }
    public int[] CategoryIds { get; set; } = [];
    [Range(1, int.MaxValue)] public int PublisherId { get; set; }
    [MinLength(1)] public int[] AuthorIds { get; set; } = [];
    public bool Active { get; set; } = true;
}
public record UserRequest([Required, MaxLength(50)] string UserName, [Required, MaxLength(120)] string FullName,
    [Required, MinLength(8)] string Password, [Required] string Role, bool Active)
{
    [OptionalEmailAddress, MaxLength(256)] public string Email { get; init; } = "";
    [VietnamesePhone, MaxLength(30)] public string PhoneNumber { get; init; } = "";
}
public record UserUpdate([Required, MaxLength(120)] string FullName, [Required] string Role, bool Active)
{
    // Contact fields are optional on the staff editor; null skips format validation.
    [OptionalEmailAddress, MaxLength(256)] public string? Email { get; init; }
    [VietnamesePhone, MaxLength(30)] public string? PhoneNumber { get; init; }
}
public record ResetPasswordRequest([Required, MinLength(8)] string NewPassword);

/// <summary>Information a visitor enters when registering a reader account.</summary>
public record RegisterRequest([Required, MaxLength(120)] string FullName,
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required, VietnamesePhone, MaxLength(30)] string PhoneNumber,
    [Required, MinLength(8)] string Password,
    [MaxLength(300)] string Address);

/// <summary>Editable contact fields for the signed-in user.</summary>
public record ProfileUpdateRequest([Required, MaxLength(120)] string FullName,
    [Required, VietnamesePhone, MaxLength(30)] string PhoneNumber, [MaxLength(300)] string Address);
public record MemberUpdateRequest([Required, MaxLength(120)] string FullName,
    [Required, VietnamesePhone, MaxLength(30)] string PhoneNumber, [MaxLength(300)] string Address,
    bool Active, bool CardLocked);

/// <summary>Changes a password after checking the current password.</summary>
public record ChangePasswordRequest([Required] string CurrentPassword,
    [Required, MinLength(8)] string NewPassword, [Required] string ConfirmPassword);

public record ReaderSummaryDto(string Id, string UserName, string FullName, string Email,
    string PhoneNumber, string Address, string CardNumber, DateOnly? CardExpiresOn, bool CardLocked, bool Active)
{
    /// <summary>Stable GUID of the library profile linked to the Identity account.</summary>
    public Guid ProfileId { get; init; }
}
public record ReaderFeeVm(int Id, string ReaderId, string ReaderName, int StartYear, int Years,
    decimal Amount, bool Paid, DateTime CreatedAt, DateTime? PaidAt);
/// <summary>Fee response shape named by the PRD Web API controller signature.</summary>
public record ReaderFeeDto(int Id, string ReaderId, string ReaderName, int StartYear, int Years,
    decimal Amount, bool Paid, DateTime CreatedAt, DateTime? PaidAt)
{
    /// <summary>Compatibility name used by existing desktop and integration-test clients.</summary>
    public int FeeId => Id;
}
public record FineDto(int Id, string ReaderId, string ReaderName, int? LoanItemId,
    string Type, decimal Amount, bool Paid, DateTime CreatedAt, DateTime? PaidAt);
public record WebBorrowRequestDto(int Id, string ReaderId, string ReaderName, int BookId,
    string Title, string CopyCode, DateTime CreatedAt, DateTime ExpiresAt, string Status)
{
    public int? LoanId { get; init; }
}
public record ReservationDto(int Id, string ReaderId, string ReaderName, int BookId,
    string Title, string? CopyCode, DateTime CreatedAt, DateTime? ReadyUntil, string Status);
public record ReviewDto(int Id, int BookId, string ReaderName, int Stars, string Comment,
    DateTime CreatedAt, bool Mine);
public record ReaderFeeCreateRequest([Required] string ReaderId, [Range(1, 10)] int Years);
public record FineCreateRequest([Required] string ReaderId, int? LoanItemId,
    [Required, RegularExpression("LATE|DAMAGE|LOST")] string Type);
public record ReviewRequest([Range(1, 5)] int Stars, [MaxLength(1000)] string Comment);
public record FinePaymentRequest([Range(0.01, 100000000)] decimal AmountReceived);
public record RenewForReaderRequest([Required] string ReaderId);
public record ReservationActionRequest([Required, RegularExpression("CANCEL|PICKUP|HOLD")] string Action);
public record DashboardDto(int BookCount, int CopyCount, int ReaderCount, int OnLoanCount,
    int PendingBorrowRequests, int WaitingReservations, decimal UnpaidFineTotal, decimal PaidFineTotal,
    decimal UnpaidFeeTotal, decimal PaidFeeTotal);
public record MonthlyBorrowDto(int Year, int Month, int LoanCount);
public record ReportRankDto(string Name, int Count);
public class BusinessException(string code, string message) : Exception(message) { public string Code { get; } = code; }
public interface IBusinessClock { DateOnly Today { get; } DateTime UtcNow { get; } }
public class BusinessClock : IBusinessClock
{
    private static readonly TimeZoneInfo VietnamTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById(OperatingSystem.IsWindows()
            ? "SE Asia Standard Time"
            : "Asia/Ho_Chi_Minh");

    public DateTime UtcNow => DateTime.UtcNow;
    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(UtcNow, VietnamTimeZone));
}
public static class LoanRules
{
    public static int DaysOverdue(DateOnly due, DateOnly today, bool returned) => returned ? 0 : Math.Max(0, today.DayNumber - due.DayNumber);
    public static string[] NormalizeCodes(string[] codes)
    {
        var normalized = codes.Select(x => x.Trim().ToUpperInvariant()).ToArray();
        if (normalized.Length == 0 || normalized.Length > 100 || normalized.Any(string.IsNullOrWhiteSpace) || normalized.Distinct().Count() != normalized.Length)
            throw new BusinessException("INVALID_COPIES", "Nhập 1–100 mã bản sao khác nhau.");
        return normalized;
    }
    public static void CheckEligibility(bool active, int current, int requested, bool overdue, PolicyVersion policy)
    {
        if (!active) throw new BusinessException("READER_BLOCKED", "Bạn đọc đã bị khóa hoặc không tồn tại.");
        if (current + requested > policy.MaxLoans) throw new BusinessException("LOAN_LIMIT", $"Vượt giới hạn {policy.MaxLoans} bản đang mượn.");
        if (overdue && policy.BlockIfOverdue) throw new BusinessException("OVERDUE", "Bạn đọc còn sách quá hạn chưa trả.");
    }

    /// <summary>Returns false for copies that are unavailable for a new loan.</summary>
    public static bool IsReadyToBorrow(string status) => status == "AVAILABLE";
    public static bool IsRelativeBookImage(string path) => !string.IsNullOrWhiteSpace(path) &&
        path.StartsWith("images/books/", StringComparison.Ordinal) && !path.Contains("..") && !path.Contains('\\') &&
        !path.Contains(':') && path.All(c => char.IsLetterOrDigit(c) || c is '/' or '.' or '-' or '_') &&
        new[] { ".png", ".jpg", ".jpeg", ".webp", ".svg" }.Any(x => path.EndsWith(x, StringComparison.OrdinalIgnoreCase));
}
