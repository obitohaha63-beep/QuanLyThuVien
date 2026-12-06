using Library.Core;
using Library.Server.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Library.Server.Services;

/// <summary>Owns reader profiles, membership fees, fines, web requests, reservations, and reviews.</summary>
public class ReaderService(LibraryDbContext db, UserManager<ApplicationUser> users, IBorrowService circulation,
    IBusinessClock clock, IFeeService fees, IFineService fines, IReviewService reviews,
    IReservationService reservations) : IReaderService
{
    /// <summary>Creates a reader account from the public registration form.</summary>
    public async Task<ReaderSummaryDto> RegisterAsync(RegisterRequest request)
    {
        InputValidation.EnsureValid(request);
        var email = request.Email.Trim();
        if (await db.EmailExistsAsync(email)) throw new BusinessException("EMAIL_EXISTS", "Email này đã được đăng ký.");
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            PhoneNumber = request.PhoneNumber.Trim(),
            FullName = request.FullName.Trim(),
            Address = request.Address.Trim(),
            CardNumber = "TV" + Guid.NewGuid().ToString("N")[..18].ToUpperInvariant()
        };
        var created = await users.CreateAsync(user, request.Password);
        EnsureIdentitySuccess(created);
        var assigned = await users.AddToRoleAsync(user, Roles.Reader);
        if (!assigned.Succeeded)
        {
            await users.DeleteAsync(user);
            EnsureIdentitySuccess(assigned);
        }
        var registration = new RegisterVm(user.FullName, user.Email ?? email, user.PhoneNumber ?? "",
            request.Password, user.Address);
        var profile = Reader.CreatePending(Guid.NewGuid(), registration);
        profile.AccountId = user.Id;
        user.CardNumber = profile.CardCode;
        EnsureIdentitySuccess(await users.UpdateAsync(user));
        db.Readers.Add(profile);
        await db.SaveChangesAsync();
        return ToReader(user) with { ProfileId = profile.Id };
    }

    /// <summary>Returns the signed-in user's personal and card information.</summary>
    public async Task<ReaderSummaryDto> ProfileAsync(string userId)
    {
        var user = await users.FindByIdAsync(userId) ?? throw new BusinessException("NOT_FOUND", "Không tìm thấy tài khoản.");
        var profile = await db.GetReaderProfileAsync(userId);
        return ToReader(user) with { ProfileId = profile?.Id ?? Guid.Empty };
    }

    /// <summary>Loads the reader profile by its GUID for the domain-oriented PRD flows.</summary>
    public async Task<ProfileVm> GetReaderProfileAsync(Guid readerProfileId)
    {
        var accountId = await db.GetReaderAccountIdAsync(readerProfileId)
            ?? throw new BusinessException("NOT_FOUND", "Không tìm thấy hồ sơ độc giả.");
        var user = await users.FindByIdAsync(accountId)
            ?? throw new BusinessException("NOT_FOUND", "Không tìm thấy tài khoản độc giả.");
        return new ProfileVm
        {
            FullName = user.FullName, Email = user.Email ?? "", PhoneNumber = user.PhoneNumber ?? "",
            Address = user.Address, CardNumber = user.CardNumber, CardExpiresOn = user.CardExpiresOn,
            CardLocked = user.CardLocked, Active = user.Active
        };
    }

    /// <summary>Returns the domain profile GUID for an authenticated Identity account.</summary>
    public async Task<Guid> GetReaderProfileIdAsync(string accountId)
    {
        var profile = await db.GetReaderProfileAsync(accountId)
            ?? throw new BusinessException("READER_PROFILE", "Tài khoản chưa có hồ sơ độc giả.");
        return profile.Id;
    }

    /// <summary>Resolves the Identity account behind a library profile GUID.</summary>
    public Task<string?> GetReaderAccountIdAsync(Guid readerProfileId)
        => db.GetReaderAccountIdAsync(readerProfileId);

    /// <summary>Updates a reader profile addressed by its domain GUID.</summary>
    public async Task UpdateReaderProfileAsync(Guid readerProfileId, ProfileUpdateRequest request)
    {
        var profile = await db.Readers.SingleOrDefaultAsync(x => x.Id == readerProfileId)
            ?? throw new BusinessException("NOT_FOUND", "Không tìm thấy hồ sơ độc giả.");
        await UpdateProfileAsync(profile.AccountId, request);
    }

    /// <summary>Updates the reader fields using the ProfileVm contract in the PRD.</summary>
    public async Task<OperationResult> UpdateReaderProfileAsync(Guid readerId, ProfileVm model)
    {
        try
        {
            await UpdateReaderProfileAsync(readerId,
                new ProfileUpdateRequest(model.FullName, model.PhoneNumber, model.Address));
            return OperationResult.Succeeded("Thông tin cá nhân đã được cập nhật.");
        }
        catch (BusinessException exception)
        {
            return OperationResult.Failed(exception.Code, exception.Message);
        }
    }

    /// <summary>Starts a card issue or renewal by creating its annual fee record.</summary>
    public Task<ReaderFee> IssueOrRenewCardAsync(Guid readerProfileId, int years)
        => fees.CreateAnnualFeeAsync(readerProfileId, years);

    /// <summary>Reads annual fee history for the reader profile identified by GUID.</summary>
    public Task<List<ReaderFeeVm>> GetReaderFeesAsync(Guid readerProfileId)
        => fees.GetReaderFeesAsync(readerProfileId);

    /// <summary>Updates contact details without allowing a reader to change their role or card status.</summary>
    public async Task UpdateProfileAsync(string userId, ProfileUpdateRequest request)
    {
        InputValidation.EnsureValid(request);
        var user = await users.FindByIdAsync(userId) ?? throw new BusinessException("NOT_FOUND", "Không tìm thấy tài khoản.");
        user.FullName = request.FullName.Trim();
        user.PhoneNumber = request.PhoneNumber.Trim();
        user.Address = request.Address.Trim();
        EnsureIdentitySuccess(await users.UpdateAsync(user));
        var profile = await db.GetReaderProfileAsync(userId);
        if (profile != null)
        {
            profile.FullName = request.FullName.Trim();
            profile.UpdateProfile(request.PhoneNumber, request.Address);
            profile.Email = user.Email ?? profile.Email;
            await db.SaveChangesAsync();
        }
    }

    /// <summary>Validates the current password before saving a new Identity password hash.</summary>
    public async Task ChangePasswordAsync(string userId, ChangePasswordRequest request)
    {
        InputValidation.EnsureValid(request);
        if (request.NewPassword != request.ConfirmPassword) throw new BusinessException("PASSWORD_CONFIRM", "Mật khẩu xác nhận không khớp.");
        var user = await users.FindByIdAsync(userId) ?? throw new BusinessException("NOT_FOUND", "Không tìm thấy tài khoản.");
        EnsureIdentitySuccess(await users.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword));
    }

    /// <summary>Searches reader profiles for the staff membership screen.</summary>
    public async Task<Page<ReaderSummaryDto>> ReadersAsync(string? q, int page)
    {
        page = Math.Max(1, page);
        var role = await db.Roles.SingleAsync(x => x.Name == Roles.Reader);
        var query = from user in db.Users.AsNoTracking()
                    join userRole in db.UserRoles on user.Id equals userRole.UserId
                    where userRole.RoleId == role.Id && (string.IsNullOrWhiteSpace(q)
                        || user.Id.Contains(q) || user.FullName.Contains(q) || user.UserName!.Contains(q)
                        || user.Email!.Contains(q) || user.PhoneNumber!.Contains(q) || user.CardNumber.Contains(q))
                    orderby user.FullName
                    select user;
        var total = await query.CountAsync();
        var rows = await query.Skip((page - 1) * 20).Take(20).ToListAsync();
        var accountIds = rows.Select(x => x.Id).ToArray();
        var profiles = await db.Readers.AsNoTracking().Where(x => accountIds.Contains(x.AccountId))
            .ToDictionaryAsync(x => x.AccountId, x => x.Id);
        return new(rows.Select(user => ToReader(user) with { ProfileId = profiles.GetValueOrDefault(user.Id) }).ToList(), total, page, 20);
    }

    /// <summary>Updates reader details and card state from the staff application.</summary>
    public async Task UpdateReaderAsync(string readerId, MemberUpdateRequest request)
    {
        InputValidation.EnsureValid(request);
        var user = await RequireReaderAsync(readerId);
        user.FullName = request.FullName.Trim();
        user.PhoneNumber = request.PhoneNumber.Trim();
        user.Address = request.Address.Trim();
        user.Active = request.Active;
        user.CardLocked = request.CardLocked;
        var profile = await db.GetReaderProfileAsync(readerId);
        if (profile != null)
        {
            profile.FullName = user.FullName;
            profile.Phone = user.PhoneNumber ?? "";
            profile.Address = user.Address;
            profile.Email = user.Email ?? profile.Email;
            profile.Active = user.Active;
            profile.CardStatus = user.CardLocked ? "LOCKED"
                : user.CardExpiresOn >= clock.Today ? "ACTIVE" : "PENDING_ACTIVATION";
        }
        EnsureIdentitySuccess(await users.UpdateAsync(user));
        await db.SaveChangesAsync();
    }

    /// <summary>Updates a reader profile addressed by its GUID rather than the login ID.</summary>
    public async Task UpdateReaderAsync(Guid readerProfileId, MemberUpdateRequest request)
    {
        var accountId = await db.GetReaderAccountIdAsync(readerProfileId)
            ?? throw new BusinessException("NOT_FOUND", "Không tìm thấy hồ sơ độc giả.");
        await UpdateReaderAsync(accountId, request);
    }

    /// <summary>Creates an annual card fee using the current policy amount.</summary>
    public Task<int> CreateReaderFeeAsync(ReaderFeeCreateRequest request)
        => fees.CreateAnnualFeeAsync(request.ReaderId, request.Years);

    /// <summary>Lists annual fees for one reader or the staff fee-management screen.</summary>
    public Task<List<ReaderFeeVm>> ReaderFeesAsync(string? readerId = null)
        => fees.GetReaderFeesAsync(readerId);

    /// <summary>Records full payment and extends the reader's card expiry date.</summary>
    public async Task PayReaderFeeAsync(int feeId, decimal amountReceived, DateTime? paidAt = null)
    {
        var result = await fees.RecordPaymentAsync(feeId, amountReceived, paidAt ?? clock.UtcNow);
        if (!result.Success)
            throw new BusinessException(result.ErrorCode ?? "FEE_PAYMENT", result.Message);
    }

    /// <summary>Lists fines for the reader or for staff review.</summary>
    public Task<List<FineDto>> FinesAsync(string? readerId = null) => fines.GetFinesAsync(readerId);

    /// <summary>Lists fine history for the reader profile identified by GUID.</summary>
    public Task<List<FineDto>> GetFinesAsync(Guid readerProfileId) => fines.GetFinesAsync(readerProfileId);

    /// <summary>Creates a configured penalty for late, damaged, or lost books.</summary>
    public Task<int> CreateFineAsync(string readerId, int? loanItemId, string type)
        => fines.CreateFineAsync(readerId, loanItemId, type);

    /// <summary>Records full payment of an outstanding fine.</summary>
    public Task PayFineAsync(int fineId, decimal amountReceived)
        => fines.CollectFineAsync(fineId, amountReceived, (DateTime?)clock.UtcNow);

    /// <summary>Records the received amount at the payment timestamp supplied by the PRD flow.</summary>
    public Task PayFineAsync(int fineId, decimal amountReceived, DateTime paidAt)
        => fines.CollectFineAsync(fineId, amountReceived, (DateTime?)paidAt);

    /// <summary>Creates and temporarily holds the next available copy requested by a reader.</summary>
    public Task<int> RequestBorrowAsync(int bookId, string readerId)
        => circulation.SubmitBorrowRequestAsync(bookId, readerId);

    /// <summary>Lists current and past web borrowing requests.</summary>
    public Task<List<WebBorrowRequestDto>> BorrowRequestsAsync(string? readerId = null)
        => circulation.BorrowRequestsAsync(readerId);

    /// <summary>Releases an unexpired web hold when its reader cancels the request.</summary>
    public Task CancelBorrowRequestAsync(int id, string readerId)
        => circulation.CancelBorrowRequestAsync(id, readerId);

    /// <summary>Confirms pickup at the library and creates the official loan for a web request.</summary>
    public Task<int> ConfirmBorrowRequestAsync(int id, string staffId)
        => circulation.ConfirmBorrowRequestAsync(id, staffId);

    /// <summary>Adds the reader to the queue after all usable copies have been checked out or held.</summary>
    public Task<int> CreateReservationAsync(int bookId, string readerId)
        => reservations.PlaceReservationAsync(readerId, bookId);

    /// <summary>Lists active and previous reservations for the reader or for staff.</summary>
    public Task<List<ReservationDto>> ReservationsAsync(string? readerId = null)
        => reservations.GetReservationsAsync(readerId);

    /// <summary>Cancels a reader's reservation and passes a freed copy to the next person in line.</summary>
    public Task CancelReservationAsync(int id, string readerId)
        => reservations.CancelReservationAsync(id, readerId);

    /// <summary>Allows staff to cancel an active reservation when a reader contacts the desk.</summary>
    public Task CancelReservationForStaffAsync(int id) => reservations.CancelReservationAsync(id);

    /// <summary>Holds the next available copy for a reservation at the staff member's request.</summary>
    public Task HoldReservationAsync(int id) => reservations.MarkReadyAsync(id);

    /// <summary>Confirms a reservation pickup and creates the official circulation loan.</summary>
    public Task<int> ConfirmReservationAsync(int id, string staffId)
        => reservations.MarkPickedUpAsync(id, staffId);

    /// <summary>Reads reviews for a public book page and marks the signed-in reader's review.</summary>
    public Task<List<ReviewDto>> ReviewsAsync(int bookId, string? readerId)
        => reviews.GetReviewsAsync(bookId, readerId);

    /// <summary>Adds or updates one review after confirming the reader borrowed the book.</summary>
    public async Task SaveReviewAsync(int bookId, string readerId, ReviewRequest request)
    {
        var profile = await db.GetReaderProfileAsync(readerId)
            ?? throw new BusinessException("READER_PROFILE", "Tài khoản chưa có hồ sơ độc giả.");
        await reviews.SubmitReviewAsync(profile.Id, bookId, request);
    }

    /// <summary>Loads a reader account or returns a consistent not-found business message.</summary>
    private async Task<ApplicationUser> RequireReaderAsync(string readerId)
    {
        var user = await users.FindByIdAsync(readerId) ?? throw new BusinessException("NOT_FOUND", "Không tìm thấy độc giả.");
        if (!await users.IsInRoleAsync(user, Roles.Reader)) throw new BusinessException("NOT_FOUND", "Không tìm thấy độc giả.");
        return user;
    }

    /// <summary>Maps an Identity account to the reader view model.</summary>
    private static ReaderSummaryDto ToReader(ApplicationUser user) => new(user.Id, user.UserName ?? "", user.FullName,
        user.Email ?? "", user.PhoneNumber ?? "", user.Address, user.CardNumber, user.CardExpiresOn, user.CardLocked, user.Active);

    /// <summary>Turns Identity validation errors into messages the forms can display.</summary>
    private static void EnsureIdentitySuccess(IdentityResult result)
    {
        if (!result.Succeeded) throw new BusinessException("ACCOUNT", string.Join(" ", result.Errors.Select(x => x.Description)));
    }

}
