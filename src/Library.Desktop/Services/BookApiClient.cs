using System.Text.Json;
using Library.Core;

namespace Library.Desktop.Services;

/// <summary>Sends typed catalog search and maintenance requests to the library API.</summary>
public sealed class BookApiClient(LibraryApiClient api) : ApiClientBase(api)
{
    /// <summary>Searches the catalog with the PRD filter object.</summary>
    public Task<PagedResult<BookListVm>> SearchBooksAsync(BookSearchVm filter)
    {
        var values = new Dictionary<string, string?>
        {
            ["q"] = filter.Q,
            ["category"] = filter.Category?.ToString(),
            ["author"] = filter.Author?.ToString(),
            ["publisher"] = filter.Publisher?.ToString(),
            ["yearFrom"] = filter.YearFrom?.ToString(),
            ["yearTo"] = filter.YearTo?.ToString(),
            ["available"] = filter.Available.ToString().ToLowerInvariant(),
            ["sort"] = filter.Sort,
            ["page"] = Math.Max(1, filter.Page).ToString()
        };
        var query = string.Join("&", values.Where(pair => pair.Value != null)
            .Select(pair => $"{pair.Key}={Uri.EscapeDataString(pair.Value!)}"));
        return Api.GetAsync<PagedResult<BookListVm>>("api/books/search?" + query);
    }

    /// <summary>Creates a new catalog record from its view model.</summary>
    public async Task<OperationResult> AddBookAsync(BookVm model)
        => ReadResult<OperationResult>(await Api.SaveAsync("api/books", model));

    /// <summary>Updates a catalog record from its view model.</summary>
    public async Task<OperationResult> UpdateBookAsync(int bookId, BookVm model)
        => ReadResult<OperationResult>(await Api.SaveAsync($"api/books/{bookId}", model, update: true));

    /// <summary>Asks the API to generate and save a batch of physical copy barcodes.</summary>
    public Task<JsonElement?> AddCopiesAsync(int bookId, int quantity, string shelf)
        => Api.AddCopiesAsync(bookId, quantity, shelf);

    /// <summary>Reads one successful typed catalog operation response.</summary>
    private static T ReadResult<T>(JsonElement? result)
        => result.HasValue
            ? JsonSerializer.Deserialize<T>(result.Value.GetRawText())!
            : throw new InvalidOperationException("Máy chủ không trả về kết quả cập nhật đầu sách.");
}
