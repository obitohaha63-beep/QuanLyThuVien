using Library.Core;

namespace Library.Desktop.Services;

/// <summary>Provides typed operations for searching, resolving, and maintaining physical copies.</summary>
public sealed class CopyApiClient(LibraryApiClient api) : ApiClientBase(api)
{
    /// <summary>Searches physical copies using server-side filters and paging.</summary>
    public Task<PagedResult<CopyDto>> SearchCopiesAsync(string? query, int page = 1)
        => Api.GetAsync<PagedResult<CopyDto>>($"api/books/copies?q={Uri.EscapeDataString(query?.Trim() ?? "")}&page={Math.Max(1, page)}");

    /// <summary>Resolves scanned barcodes to the database IDs used by the loan service.</summary>
    public Task<List<CopyDto>> ResolveBarcodesAsync(IEnumerable<string> barcodes)
    {
        var query = string.Join("&barcodes=", barcodes.Select(Uri.EscapeDataString));
        return Api.GetAsync<List<CopyDto>>("api/books/copies/resolve?barcodes=" + query);
    }

    /// <summary>Loads catalog rows for the copy-management book selector.</summary>
    public Task<PagedResult<BookDto>> SearchBooksAsync(int page = 1)
        => Api.GetAsync<PagedResult<BookDto>>($"api/books?page={Math.Max(1, page)}");

    /// <summary>Updates shelf and copy condition through the copy API.</summary>
    public async Task<OperationResult> UpdateCopyAsync(int copyId, CopyUpdate request)
    {
        await Api.SaveAsync($"api/books/copies/{copyId}", request, update: true);
        return OperationResult.Succeeded("Thông tin bản sao đã được cập nhật.");
    }

    /// <summary>Deletes one unused copy through the copy API.</summary>
    public Task DeleteCopyAsync(int copyId) => Api.DeleteAsync($"api/books/copies/{copyId}");
}
