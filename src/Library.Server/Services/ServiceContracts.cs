using Library.Core;

namespace Library.Server.Services;

/// <summary>Contract used by Web and API presentation layers for authentication.</summary>
public interface IAuthService
{
    Task<OperationResult> RegisterReaderAsync(RegisterVm model);
    Task<AuthResult> AuthenticateAsync(string userName, string password);
}

/// <summary>Contract for reader profiles and reader-facing operations.</summary>
public interface IReaderService
{
    Task<ProfileVm> GetReaderProfileAsync(Guid readerProfileId);
    Task<Guid> GetReaderProfileIdAsync(string accountId);
    Task<string?> GetReaderAccountIdAsync(Guid readerProfileId);
    Task<OperationResult> UpdateReaderProfileAsync(Guid readerProfileId, ProfileVm model);
    Task<List<ReaderFeeVm>> GetReaderFeesAsync(Guid readerProfileId);
    Task<List<ReaderFeeVm>> ReaderFeesAsync(string? readerId = null);
    Task<List<FineDto>> FinesAsync(string? readerId = null);
    Task<List<FineDto>> GetFinesAsync(Guid readerProfileId);
    Task<List<ReviewDto>> ReviewsAsync(int bookId, string? readerId);
    Task SaveReviewAsync(int bookId, string readerId, ReviewRequest request);
    Task<Page<ReaderSummaryDto>> ReadersAsync(string? q, int page);
    Task UpdateReaderAsync(Guid readerProfileId, MemberUpdateRequest request);
    Task ChangePasswordAsync(string userId, ChangePasswordRequest request);
    Task CancelBorrowRequestAsync(int id, string readerId);
    Task CancelReservationAsync(int id, string readerId);
    Task CancelReservationForStaffAsync(int id);
    Task<List<WebBorrowRequestDto>> BorrowRequestsAsync(string? readerId = null);
    Task<List<ReservationDto>> ReservationsAsync(string? readerId = null);
    Task<int> RequestBorrowAsync(int bookId, string readerId);
    Task<int> CreateReservationAsync(int bookId, string readerId);
    Task<int> ConfirmBorrowRequestAsync(int id, string staffId);
    Task HoldReservationAsync(int id);
    Task<int> ConfirmReservationAsync(int id, string staffId);
    Task<int> CreateFineAsync(string readerId, int? loanItemId, string type);
    Task PayFineAsync(int fineId, decimal amountReceived, DateTime paidAt);
    Task PayFineAsync(int fineId, decimal amountReceived);
}

/// <summary>Contract for catalog queries and book maintenance.</summary>
public interface IBookService
{
    Task<PagedResult<BookListVm>> SearchBooksAsync(BookSearchVm filter);
    Task<BookDetailVm> GetBookDetailAsync(int bookId);
    Task<MetadataDto> MetadataAsync();
    Task<OperationResult> AddBookAsync(BookVm model);
    Task<OperationResult> UpdateBookAsync(int bookId, BookVm model);
    Task<List<BookCopy>> AddCopiesAsync(int bookId, int quantity, string shelf);
    Task<PagedResult<CopyDto>> SearchCopiesAsync(int? bookId, string? query, int page);
    Task<List<CopyDto>> ResolveCopiesAsync(string[] barcodes);
    Task<int> CreateCopyAsync(CopyRequest request);
    Task UpdateCopyAsync(int copyId, CopyUpdate request);
    Task DeleteCopyAsync(int copyId);
    Task SaveMetadataAsync(string kind, int? id, NamedRequest request);
    Task DeleteMetadataAsync(string kind, int id);
    Task DeleteAsync(int id);
}

/// <summary>Contract for the staff circulation and reader history flows.</summary>
public interface IBorrowService
{
    Task<int> BorrowAsync(BorrowRequest request, string staffId, int? webRequestId = null, int? reservationId = null);
    Task<int> SubmitBorrowRequestAsync(int bookId, string readerId);
    Task<List<WebBorrowRequestDto>> BorrowRequestsAsync(string? readerId = null);
    Task CancelBorrowRequestAsync(int requestId, string readerId);
    Task<int> ConfirmBorrowRequestAsync(int requestId, string staffId);
    Task<PolicyVersion> CheckWebRequestEligibilityAsync(string readerId);
    Task<BorrowRequestResult> SubmitBorrowRequestAsync(Guid readerId, int bookId);
    Task<OperationResult> CreateLoanAsync(Guid readerId, Guid staffId, List<int> copyIds, int? requestId);
    Task<ReturnResult> ReturnBookAsync(string copyBarcode, CopyCondition condition, Guid staffId);
    Task<OperationResult> RenewLoanAsync(Guid readerId, int loanId, bool isLibrarian);
    Task<DateOnly> RenewLoanDateAsync(Guid readerId, int loanId, bool isLibrarian = false);
    Task<PagedResult<BorrowHistoryVm>> GetBorrowHistoryAsync(Guid? readerId, HistoryFilterVm filter);
    Task<Page<LoanDto>> GetBorrowHistoryAsync(Guid? readerId, BorrowHistoryFilter filter, int? loanId = null);
    Task<Page<LoanDto>> QueryAsync(string? readerId, bool active, bool overdue, DateOnly? from, DateOnly? to,
        int page = 1, int? loanId = null, string? search = null);
}

/// <summary>Contract for reader-card fee creation, listing, and payment.</summary>
public interface IFeeService
{
    Task<List<ReaderFeeVm>> GetReaderFeesAsync(string? readerId);
    Task<List<ReaderFeeVm>> GetReaderFeesAsync(Guid readerProfileId);
    Task<int> CreateAnnualFeeAsync(string readerId, int years);
    Task<ReaderFee> CreateAnnualFeeAsync(Guid readerProfileId, int years);
    Task RecordPaymentAsync(int feeId, decimal amountPaid, DateTime? paidAt = null);
    Task<OperationResult> RecordPaymentAsync(int feeId, decimal amountPaid, DateTime paidAt);
}

/// <summary>Contract for reader reservations and staff pickup operations.</summary>
public interface IReservationService
{
    Task<int> PlaceReservationAsync(string readerId, int bookId);
    Task<OperationResult> PlaceReservationAsync(Guid readerProfileId, int bookId);
    Task<List<ReservationDto>> GetReservationsAsync(string? readerId);
    Task MarkReadyAsync(int reservationId);
    Task<int> MarkPickedUpAsync(int reservationId, string staffId);
    Task<int> MarkPickedUpAsync(int reservationId, Guid staffProfileId);
    Task CancelReservationAsync(int reservationId, string? readerId = null);
}

/// <summary>Contract for fine calculation, creation, and collection.</summary>
public interface IFineService
{
    Task<List<FineDto>> GetFinesAsync(string? readerId);
    Task<List<FineDto>> GetFinesAsync(Guid readerProfileId);
    Task<int> CreateFineAsync(string readerId, int? loanItemId, string fineType);
    Task<Fine> CreateFineAsync(FineVm model);
    Task CollectFineAsync(int fineId, decimal amountPaid, DateTime? paidAt = null);
    Task<OperationResult> CollectFineAsync(int fineId, decimal amountPaid, DateTime paidAt);
    Task<decimal> CalculateFineAsync(Loan loan, DateTime returnedAt, string condition);
}

/// <summary>Contract for current and versioned circulation policy.</summary>
public interface IPolicyService
{
    Task<PolicyVersion> GetCurrentPolicyAsync();
    Task<OperationResult> UpdatePolicyAsync(PolicyVm model);
}

/// <summary>Contract for Manager and Librarian account operations.</summary>
public interface IStaffService
{
    Task<Page<UserDto>> UsersAsync(string? query, string role, int page, bool isManager);
    Task<Guid> GetStaffProfileIdAsync(string accountId);
    Task<OperationResult> CreateStaffAsync(StaffVm model);
    Task UpdateStaffAsync(string accountId, UserUpdate model, bool isManager, string actorId);
    Task<OperationResult> AssignRoleAsync(string accountId, string role);
    Task ResetPasswordAsync(string accountId, string newPassword, bool isManager);
}

/// <summary>Contract for policy-based review eligibility and persistence.</summary>
public interface IReviewService
{
    Task<List<ReviewDto>> GetReviewsAsync(int bookId, string? accountId);
    Task SubmitReviewAsync(Guid readerProfileId, int bookId, ReviewRequest model);
    Task<OperationResult> SubmitReviewAsync(Guid readerId, ReviewVm model);
}

/// <summary>Contract for statistics and spreadsheet export.</summary>
public interface IReportService
{
    Task<StatisticsVm> BuildLoanStatisticsAsync(DateTime from, DateTime to);
    Task<DashboardDto> GetDashboardAsync(DateOnly? from, DateOnly? to);
    Task<List<MonthlyBorrowDto>> GetMonthlyBorrowsAsync(DateOnly? from, DateOnly? to);
    Task<List<ReportRankDto>> GetTopBooksAsync(DateOnly? from, DateOnly? to);
    Task<List<ReportRankDto>> GetTopReadersAsync(DateOnly? from, DateOnly? to);
    Task<Page<LoanDto>> GetOverdueAsync(DateOnly? from, DateOnly? to, int page);
    Task<byte[]> ExportExcelAsync(DateTime from, DateTime to);
    Task<byte[]> ExportCsvAsync(DateTime? from, DateTime? to);
}

