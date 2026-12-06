using Library.Core;
using System.Text.Json;

namespace Library.Desktop.Services;

/// <summary>Typed HTTP client for borrowing, returns, renewals, and history.</summary>
public sealed class BorrowApiClient(LibraryApiClient api) : ApiClientBase(api)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>Creates a loan through the typed request model used in the PRD.</summary>
    public async Task<OperationResult> CreateLoanAsync(CreateLoanDto dto)
    {
        var response = await Api.SaveAsync("api/borrows", dto);
        return ReadResult<OperationResult>(response);
    }

    /// <summary>Loads the Web borrow-request queue for a librarian to confirm at the desk.</summary>
    public Task<List<WebBorrowRequestDto>> GetBorrowRequestsAsync()
        => Api.GetAsync<List<WebBorrowRequestDto>>("api/borrow-requests");

    /// <summary>Returns one copy and receives the server-calculated fine and status.</summary>
    public async Task<ReturnResult> ReturnBookAsync(ReturnBookDto dto)
    {
        var response = await Api.SaveAsync("api/borrows/return", dto);
        return ReadResult<ReturnResult>(response);
    }

    /// <summary>Loads a reader or staff borrowing history using the PRD filter contract.</summary>
    public Task<PagedResult<BorrowHistoryVm>> GetBorrowHistoryAsync(Guid? readerId, HistoryFilterVm filter)
    {
        var query = new List<string>
        {
            $"active={filter.Active.ToString().ToLowerInvariant()}",
            $"overdue={filter.Overdue.ToString().ToLowerInvariant()}",
            $"page={Math.Max(1, filter.Page)}"
        };
        if (readerId.HasValue) query.Add($"readerProfileId={readerId.Value}");
        if (filter.From.HasValue) query.Add($"from={filter.From:yyyy-MM-dd}");
        if (filter.To.HasValue) query.Add($"to={filter.To:yyyy-MM-dd}");
        if (!string.IsNullOrWhiteSpace(filter.Search)) query.Add($"search={Uri.EscapeDataString(filter.Search.Trim())}");
        return Api.GetAsync<PagedResult<BorrowHistoryVm>>("api/borrows/history?" + string.Join("&", query));
    }

    /// <summary>Renews the selected loan item for the chosen reader profile.</summary>
    public async Task<OperationResult> RenewLoanAsync(int loanId, Guid readerId)
    {
        var response = await Api.SaveAsync($"api/borrows/{loanId}/renew-for-reader", new RenewLoanProfileRequest(readerId));
        return ReadResult<OperationResult>(response);
    }


    /// <summary>Deserializes one successful typed operation response.</summary>
    private static T ReadResult<T>(JsonElement? response)
        => ApiClientBase.ReadResult<T>(response);
}
