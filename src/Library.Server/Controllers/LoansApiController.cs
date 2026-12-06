using Library.Core;
using Library.Server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Library.Server.Controllers;

/// <summary>Compatibility routes that map older callers to the same PRD business-service contracts.</summary>
[ApiController, Authorize, Route("api/loans")]
public class LoansApiController(IBorrowService borrowing, IReaderService readers,
    IStaffService staff) : ControllerBase
{
    /// <summary>Maps barcode selections to the PRD GUID loan operation.</summary>
    [Authorize(Roles = Roles.Staff), HttpPost]
    public async Task<ActionResult<OperationResult>> BorrowAsync([FromBody] BorrowRequest request)
    {
        var staffAccountId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var loanId = await borrowing.BorrowAsync(request, staffAccountId);
        var result = OperationResult.Succeeded("Phiếu mượn đã được tạo.") with { EntityId = loanId };
        return Ok(result);
    }

    /// <summary>Maps a legacy return payload to the PRD return DTO and service method.</summary>
    [Authorize(Roles = Roles.Staff), HttpPost("return")]
    public async Task<ActionResult<ReturnResult>> ReturnAsync([FromBody] ReturnRequest request)
    {
        if (!Enum.TryParse<CopyCondition>(request.Condition, ignoreCase: true, out var condition))
            return BadRequest(OperationResult.Fail("COPY_CONDITION", "Chọn tình trạng tốt, hư hỏng hoặc thất lạc."));
        var staffProfileId = await staff.GetStaffProfileIdAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await borrowing.ReturnBookAsync(request.CopyCode, condition, staffProfileId);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>Renews the signed-in reader's selected loan using the PRD result contract.</summary>
    [Authorize(Roles = Roles.Reader), HttpPost("{loanItemId:int}/renew")]
    public async Task<ActionResult<OperationResult>> RenewAsync(int loanItemId)
    {
        var readerProfileId = await readers.GetReaderProfileIdAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await borrowing.RenewLoanAsync(readerProfileId, loanItemId, isLibrarian: false);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>Renews a reader's selected loan when requested by an authorized librarian.</summary>
    [Authorize(Roles = Roles.Staff), HttpPost("{loanItemId:int}/renew-for-reader")]
    public async Task<ActionResult<OperationResult>> RenewForReaderAsync(int loanItemId,
        [FromBody] RenewForReaderRequest request)
    {
        var readerProfileId = await readers.GetReaderProfileIdAsync(request.ReaderId);
        var result = await borrowing.RenewLoanAsync(readerProfileId, loanItemId, isLibrarian: true);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>Returns a reader's loan history in the older Page shape expected by existing callers.</summary>
    [Authorize(Roles = Roles.Reader), HttpGet("mine")]
    public async Task<ActionResult<Page<LoanDto>>> MineAsync(bool active = false,
        DateOnly? from = null, DateOnly? to = null, int page = 1)
    {
        var readerProfileId = await readers.GetReaderProfileIdAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await borrowing.GetBorrowHistoryAsync(readerProfileId,
            new HistoryFilterVm(active, false, from, to, page));
        return Ok(ToLegacyPage(result));
    }

    /// <summary>Returns filtered history for staff using the shared PRD history query.</summary>
    [Authorize(Roles = Roles.Staff), HttpGet]
    public async Task<ActionResult<Page<LoanDto>>> GetAsync(string? readerId = null, bool active = false,
        bool overdue = false, DateOnly? from = null, DateOnly? to = null, int page = 1, string? search = null)
    {
        Guid? readerProfileId = null;
        if (!string.IsNullOrWhiteSpace(readerId))
            readerProfileId = await readers.GetReaderProfileIdAsync(readerId);
        var result = await borrowing.GetBorrowHistoryAsync(readerProfileId,
            new HistoryFilterVm(active, overdue, from, to, page, search));
        return Ok(ToLegacyPage(result));
    }

    /// <summary>Maps PRD history rows to the previous response type without querying data again.</summary>
    private static Page<LoanDto> ToLegacyPage(PagedResult<BorrowHistoryVm> result)
        => new(result.Items.Select(item => new LoanDto(item.Id, item.LoanId, item.ReaderId,
            item.ReaderName, item.CopyCode, item.Title, item.BorrowedAt, item.DueDate,
            item.ReturnedAt, item.Status, item.DaysOverdue)
        { ReaderProfileId = item.ReaderProfileId }).ToList(), result.Total, result.PageNumber, result.Size);
}
