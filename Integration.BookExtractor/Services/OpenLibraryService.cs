using Domain.Enums;
using Integration.BookExtractor.Interfaces;
using Integration.BookExtractor.Mappers;
using Integration.BookExtractor.Models.Common;
using Integration.BookExtractor.Models.OpenLibrary;

namespace Integration.BookExtractor.Services;

internal sealed class OpenLibraryService(IHttpService httpService) : IOpenLibraryService
{
    private const SourceEnum Source = SourceEnum.OpenLibrary;

    public Task<Page<WorkExtractionDto>> SearchByTitleAsync(string title, int offset = 0,
        int limit = 20, CancellationToken cancellationToken = default)
    {
        return SearchAsync("title", title, offset, limit, cancellationToken);
    }

    public Task<Page<WorkExtractionDto>> SearchByAuthorAsync(string author, int offset = 0,
        int limit = 20, CancellationToken cancellationToken = default)
    {
        return SearchAsync("author", author, offset, limit, cancellationToken);
    }

    private async Task<Page<WorkExtractionDto>> SearchAsync(string field, string term,
        int offset, int limit, CancellationToken cancellationToken)
    {
        Query.ValidatePage(offset, limit, 100);
        var path = $"search.json?{field}={Query.Encode(term)}&offset={offset}&limit={limit}" +
            "&fields=key,title,author_key,author_name";
        var result = await httpService.GetAsync<SearchResponse>(Source, path, cancellationToken);
        return new((result?.Docs ?? []).OfType<Work>().Select(OpenLibraryMapper.Map).ToArray(),
            result?.NumFound, offset, limit);
    }

    public async Task<Page<BookExtractionDto>> GetEditionsAsync(string workId, int offset = 0,
        int limit = 20, CancellationToken cancellationToken = default)
    {
        Query.ValidatePage(offset, limit, 100);
        var path = $"works/{Query.Encode(workId)}/editions.json?offset={offset}&limit={limit}";
        var result = await httpService.GetAsync<EditionsResponse>(Source, path, cancellationToken);
        return new((result?.Entries ?? []).OfType<Edition>().Select(OpenLibraryMapper.Map).ToArray(),
            result?.Size, offset, limit);
    }

    public async Task<WorkExtractionDto?> GetWorkAsync(string workId, CancellationToken cancellationToken = default)
    {
        var result = await httpService.GetAsync<Work>(Source, $"works/{Query.Encode(workId)}.json", cancellationToken);
        return result == null ? null : OpenLibraryMapper.Map(result);
    }

    public async Task<BookExtractionDto?> GetEditionAsync(string editionId, CancellationToken cancellationToken = default)
    {
        var result = await httpService.GetAsync<Edition>(Source, $"books/{Query.Encode(editionId)}.json", cancellationToken);
        return result == null ? null : OpenLibraryMapper.Map(result);
    }

    public async Task<AuthorExtractionDto?> GetAuthorAsync(string authorId, CancellationToken cancellationToken = default)
    {
        var result = await httpService.GetAsync<Author>(Source, $"authors/{Query.Encode(authorId)}.json", cancellationToken);
        return result == null ? null : OpenLibraryMapper.Map(result);
    }

    public async Task<BookExtractionDto?> GetByIsbnAsync(string isbn, CancellationToken cancellationToken = default)
    {
        var result = await httpService.GetAsync<Edition>(Source, $"isbn/{Query.Encode(isbn)}.json", cancellationToken);
        return result == null ? null : OpenLibraryMapper.Map(result);
    }
}
