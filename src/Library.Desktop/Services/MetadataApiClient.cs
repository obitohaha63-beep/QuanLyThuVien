using Library.Core;

namespace Library.Desktop.Services;

/// <summary>Provides typed access to author, category, and publisher maintenance operations.</summary>
public sealed class MetadataApiClient(LibraryApiClient api) : ApiClientBase(api)
{
    /// <summary>Loads available lookup values for book and metadata screens.</summary>
    public Task<MetadataDto> GetMetadataAsync() => Api.GetAsync<MetadataDto>("api/books/metadata");

    /// <summary>Adds or updates one lookup value through the Manager metadata route.</summary>
    public Task SaveMetadataAsync(string kind, int? id, NamedRequest request)
        => Api.SaveAsync($"api/metadata/{kind}" + (id.HasValue ? $"/{id.Value}" : ""), request, id.HasValue);

    /// <summary>Deletes one lookup value through the Manager metadata route.</summary>
    public Task DeleteMetadataAsync(string kind, int id)
        => Api.DeleteAsync($"api/metadata/{kind}/{id}");
}
