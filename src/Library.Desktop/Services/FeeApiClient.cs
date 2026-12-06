using System.Text.Json;
using Library.Core;

namespace Library.Desktop.Services;

/// <summary>Sends reader-card fee requests using the contracts documented in the PRD.</summary>
public sealed class FeeApiClient(LibraryApiClient api) : ApiClientBase(api)
{
    /// <summary>Loads card-fee rows for one reader profile.</summary>
    public Task<List<ReaderFeeVm>> GetReaderFeesAsync(Guid readerProfileId)
        => Api.GetAsync<List<ReaderFeeVm>>($"api/fees?readerProfileId={readerProfileId}");

    /// <summary>Loads annual fee rows for a reader selected by the staff search screen.</summary>
    public Task<List<ReaderFeeVm>> GetReaderFeesAsync(string readerAccountId)
        => Api.GetAsync<List<ReaderFeeVm>>($"api/fees?readerId={Uri.EscapeDataString(readerAccountId)}");

    /// <summary>Creates the annual card fee for the selected reader and requested term.</summary>
    public async Task<ReaderFeeDto> CreateAnnualFeeAsync(CreateFeeDto request)
    {
        var result = await Api.SaveAsync("api/fees", request);
        return ApiClientBase.ReadResult<ReaderFeeDto>(result, "Máy chủ không trả về kết quả thu phí.");
    }

    /// <summary>Records payment of one fee and returns the server operation result.</summary>
    public async Task<OperationResult> RecordPaymentAsync(int feeId, PayFeeDto request)
    {
        var result = await Api.SaveAsync($"api/fees/{feeId}/pay", request);
        return ApiClientBase.ReadResult<OperationResult>(result, "Máy chủ không trả về kết quả thu phí.");
    }
}
