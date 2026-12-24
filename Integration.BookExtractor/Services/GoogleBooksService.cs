using Domain.Enums;
using Integration.BookExtractor.Interfaces;
using Integration.BookExtractor.Mappers;
using Integration.BookExtractor.Models.Common;
using Integration.BookExtractor.Models.GoogleBooks;

namespace Integration.BookExtractor.Services;

internal sealed class GoogleBooksService(IHttpService http) : IGoogleBooksService
{
    private const SourceEnum Source = SourceEnum.GoogleBooks;

    public Task<Page<BookExtractionDto>> SearchByTitleAsync(string title, int offset = 0,
        int limit = 20, string? language = null, CancellationToken ct = default) =>
        SearchAsync("intitle", title, offset, limit, language, ct);

    public Task<Page<BookExtractionDto>> SearchByAuthorAsync(string author, int offset = 0,
        int limit = 20, string? language = null, CancellationToken ct = default) =>
        SearchAsync("inauthor", author, offset, limit, language, ct);

    public Task<Page<BookExtractionDto>> SearchByIsbnAsync(string isbn, int offset = 0,
        int limit = 20, string? language = null, CancellationToken ct = default) =>
        SearchAsync("isbn", isbn, offset, limit, language, ct);

    private async Task<Page<BookExtractionDto>> SearchAsync(string field, string term,
        int offset, int limit, string? language, CancellationToken ct)
    {
        Query.ValidatePage(offset, limit, 40);
        var path = $"volumes?q={field}:{Query.Encode(term)}&startIndex={offset}&maxResults={limit}";
        if (!string.IsNullOrWhiteSpace(language))
            path += $"&langRestrict={Query.Encode(language)}";
        var result = await http.GetAsync<SearchResponse>(Source, path, ct);
        return new((result?.Items ?? []).OfType<Volume>().Select(GoogleBooksMapper.Map).ToArray(),
            result?.TotalItems, offset, limit);
    }

    public async Task<BookExtractionDto?> GetVolumeAsync(string volumeId, CancellationToken ct = default)
    {
        var result = await http.GetAsync<Volume>(Source, $"volumes/{Query.Encode(volumeId)}", ct);
        return result == null ? null : GoogleBooksMapper.Map(result);
    }
}
