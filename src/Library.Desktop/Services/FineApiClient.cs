using Library.Core;

namespace Library.Desktop.Services;

/// <summary>Provides typed operations for fines, outstanding balances, and payment collection.</summary>
public sealed class FineApiClient(LibraryApiClient api) : ApiClientBase(api)
{
    /// <summary>Loads fines for one reader profile, or all fines when no profile is selected.</summary>
    public Task<List<FineDto>> GetFinesAsync(Guid readerProfileId)
    {
        // The staff endpoint returns the complete list when no reader filter is supplied.
        var path = readerProfileId == Guid.Empty
            ? "api/fines"
            : $"api/fines?readerProfileId={readerProfileId}";
        return Api.GetAsync<List<FineDto>>(path);
    }

    /// <summary>Records the selected full fine payment.</summary>
    public async Task<OperationResult> CollectFineAsync(int fineId, decimal amountPaid, DateTime paidAt)
        => ReadResult<OperationResult>(await Api.SaveAsync($"api/fines/{fineId}/pay",
            new PayFeeDto(amountPaid, paidAt)));
}
