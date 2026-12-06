using Library.Core;

namespace Library.Desktop.Services;

/// <summary>Provides typed access to reader profiles and library-card history.</summary>
public sealed class ReaderApiClient(LibraryApiClient api) : ApiClientBase(api)
{
    /// <summary>Searches and pages reader records for the staff management screen.</summary>
    public Task<PagedResult<ReaderSummaryDto>> SearchReadersAsync(string? query, int page = 1)
        => Api.GetAsync<PagedResult<ReaderSummaryDto>>($"api/readers?q={Uri.EscapeDataString(query?.Trim() ?? "")}&page={Math.Max(1, page)}");

    /// <summary>Updates contact and card flags for the selected reader profile.</summary>
    public async Task<OperationResult> UpdateReaderAsync(Guid readerProfileId, MemberUpdateRequest request)
    {
        await Api.UpdateReaderAsync(readerProfileId, request);
        return OperationResult.Succeeded("Thông tin độc giả đã được cập nhật.");
    }
}
