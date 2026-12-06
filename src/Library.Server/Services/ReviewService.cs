using Library.Core;
using Library.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace Library.Server.Services;

/// <summary>Owns book-review eligibility, persistence, and public review queries.</summary>
public sealed class ReviewService(LibraryDbContext db, IBusinessClock clock) : IReviewService
{
    /// <summary>Returns public reviews and marks the signed-in reader's own row.</summary>
    public async Task<List<ReviewDto>> GetReviewsAsync(int bookId, string? accountId)
    {
        var rows = await db.Reviews.AsNoTracking().Where(review => review.BookId == bookId)
            .OrderByDescending(review => review.CreatedAt).Take(100).ToListAsync();
        var accountIds = rows.Select(review => review.ReaderId).Distinct().ToArray();
        var names = await db.Users.AsNoTracking().Where(user => accountIds.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, user => user.FullName);
        return rows.Select(review => new ReviewDto(review.Id, review.BookId,
            names.GetValueOrDefault(review.ReaderId, "Độc giả"), review.Stars, review.Comment,
            review.CreatedAt, review.ReaderId == accountId)).ToList();
    }

    /// <summary>Saves a review after confirming the reader has borrowed the selected book.</summary>
    public async Task SubmitReviewAsync(Guid readerProfileId, int bookId, ReviewRequest model)
    {
        InputValidation.EnsureValid(model);
        var reader = await db.Readers.SingleOrDefaultAsync(profile => profile.Id == readerProfileId)
            ?? throw new BusinessException("READER_PROFILE", "Không tìm thấy hồ sơ độc giả.");
        if (!await db.HasBorrowedBookAsync(readerProfileId, bookId))
            throw new BusinessException("REVIEW_NOT_ELIGIBLE", "Cần mượn sách trước khi đánh giá.");
        var review = await db.Reviews.SingleOrDefaultAsync(row => row.BookId == bookId
            && row.ReaderProfileId == readerProfileId);
        if (review == null)
            db.Reviews.Add(Review.Create(reader.AccountId, readerProfileId, bookId, model.Stars, model.Comment));
        else
            review.Update(model.Stars, model.Comment, clock.UtcNow);
        await db.SaveChangesAsync();
    }

    /// <summary>Returns the sequence-diagram operation result for a new or updated review.</summary>
    public async Task<OperationResult> SubmitReviewAsync(Guid readerId, ReviewVm model)
    {
        try
        {
            await SubmitReviewAsync(readerId, model.BookId, new ReviewRequest(model.Stars, model.Comment));
            return OperationResult.Succeeded("Đã lưu đánh giá.");
        }
        catch (BusinessException exception)
        {
            return OperationResult.Fail(exception.Code, exception.Message);
        }
    }
}
