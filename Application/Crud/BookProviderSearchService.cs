using Domain.Entities;
using Domain.Enums;
using Domain.Services;
using Integration.BookExtractor.Interfaces;
using Integration.BookExtractor.Models.Common;
using Integration.BookExtractor.Options;
using Microsoft.Extensions.Options;

namespace Application.Crud;

public sealed class BookProviderSearchService(
    IOpenLibraryService openLibraryService,
    IGoogleBooksService googleBooksService,
    IBrasilApiService brasilApiService,
    IOptions<BookExtractorOptions> options)
{
    public async Task<BookExtractionDto> FindEdition(string title, string? fallbackIsbn,
        CancellationToken cancellationToken)
    {
        var openLibraryResult = await SearchOpenLibrary(title, cancellationToken);
        if (openLibraryResult.Edition != null)
        {
            return openLibraryResult.Edition;
        }

        var results = await googleBooksService.SearchByTitleAsync(title, cancellationToken: cancellationToken);
        var matches = RankEditions(results.Items.Where(volume => MatchesTitle(volume, title))).ToList();
        var googleEdition = matches.FirstOrDefault(HasAuthorAndPublisher);
        if (googleEdition != null && options.Value.AllowGoogleBooksPersistence)
        {
            return googleEdition;
        }

        var isbn = fallbackIsbn ?? matches.Select(volume => volume.Isbn13 ?? volume.Isbn10)
            .FirstOrDefault(value => value != null) ?? openLibraryResult.Isbn;
        var brazilianEdition = await SearchBrasilApi(title, isbn, cancellationToken);
        if (brazilianEdition != null && HasAuthorAndPublisher(brazilianEdition))
        {
            return brazilianEdition;
        }

        if (googleEdition != null)
        {
            throw new GoogleBooksPersistenceDisabledException();
        }
        throw new ResourceNotFoundException();
    }

    private async Task<(BookExtractionDto? Edition, string? Isbn)> SearchOpenLibrary(
        string title, CancellationToken cancellationToken)
    {
        var results = await openLibraryService.SearchByTitleAsync(title, cancellationToken: cancellationToken);
        var work = results.Items.FirstOrDefault(candidate =>
            string.Equals(candidate.Title?.Trim(), title, StringComparison.OrdinalIgnoreCase));
        if (work == null)
        {
            return (null, null);
        }

        var details = await openLibraryService.GetWorkAsync(work.SourceId, cancellationToken);
        if (details != null)
        {
            work = details with { Authors = work.Authors.Count > 0 ? work.Authors : details.Authors };
        }

        var editions = await openLibraryService.GetEditionsAsync(work.SourceId, limit: 100,
            cancellationToken: cancellationToken);
        var matches = RankEditions(editions.Items.Where(edition =>
            string.IsNullOrWhiteSpace(edition.Title) || MatchesTitle(edition, title))).ToList();
        var isbn = matches.Select(edition => edition.Isbn13 ?? edition.Isbn10).FirstOrDefault(value => value != null);
        var edition = matches.FirstOrDefault(candidate => candidate.Publishers.Count > 0 &&
            (candidate.Authors.Count > 0 || work.Authors.Count > 0));
        if (edition == null)
        {
            return (null, isbn);
        }

        var author = await ResolveEditionAuthor(edition, work, cancellationToken);
        if (string.IsNullOrWhiteSpace(author?.Name))
        {
            return (null, isbn);
        }

        var cover = edition.CoverImageSourceUrl;
        if (string.IsNullOrWhiteSpace(cover) || cover.Contains("/b/isbn/"))
        {
            cover = work.CoverImageSourceUrl ?? cover;
        }

        return (edition with
        {
            Title = string.IsNullOrWhiteSpace(edition.Title) ? title : edition.Title,
            Description = string.IsNullOrWhiteSpace(edition.Description) ? work.Description : edition.Description,
            CoverImageSourceUrl = cover,
            Authors = [author]
        }, isbn);
    }

    public async Task<BookExtractionDto?> FindSavedEdition(Book book, CancellationToken cancellationToken)
    {
        if (book.Source == SourceEnum.OpenLibrary && !string.IsNullOrWhiteSpace(book.SourceId))
        {
            var edition = await openLibraryService.GetEditionAsync(book.SourceId, cancellationToken);
            if (edition != null)
            {
                return edition;
            }
        }

        var isbn = string.IsNullOrWhiteSpace(book.Isbn13) ? book.Isbn10 : book.Isbn13;
        if (book.Source == SourceEnum.BrasilApi)
        {
            return await SearchBrasilApi(book.Title, isbn ?? book.SourceId, cancellationToken);
        }

        if (book.Source == SourceEnum.GoogleBooks && options.Value.AllowGoogleBooksPersistence &&
            !string.IsNullOrWhiteSpace(book.SourceId))
        {
            var volume = await googleBooksService.GetVolumeAsync(book.SourceId, cancellationToken);
            if (volume != null)
            {
                return volume;
            }
        }

        if (string.IsNullOrWhiteSpace(isbn))
        {
            return null;
        }

        if (book.Source != SourceEnum.OpenLibrary)
        {
            var edition = await openLibraryService.GetByIsbnAsync(isbn, cancellationToken);
            if (edition != null)
            {
                return edition;
            }
        }

        return await FindByIsbn(book.Title, isbn, cancellationToken);
    }

    private async Task<BookExtractionDto?> FindByIsbn(string title, string isbn, CancellationToken cancellationToken)
    {
        var results = await googleBooksService.SearchByIsbnAsync(isbn, cancellationToken: cancellationToken);
        var volume = results.Items.FirstOrDefault(candidate => MatchesTitle(candidate, title) &&
            (candidate.Isbn10 == isbn || candidate.Isbn13 == isbn));
        if (volume != null && options.Value.AllowGoogleBooksPersistence)
        {
            return volume;
        }

        return await SearchBrasilApi(title, isbn, cancellationToken);
    }

    private async Task<BookExtractionDto?> SearchBrasilApi(string title, string? isbn, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(isbn))
        {
            return null;
        }
        var edition = await brasilApiService.GetByIsbnAsync(isbn, cancellationToken);
        return edition != null && MatchesTitle(edition, title) ? edition : null;
    }

    private static bool MatchesTitle(BookExtractionDto edition, string title)
    {
        return string.Equals(edition.Title?.Trim(), title.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    private static bool HasAuthorAndPublisher(BookExtractionDto edition)
    {
        return edition.Authors.Count > 0 && edition.Publishers.Count > 0;
    }

    private static IEnumerable<BookExtractionDto> RankEditions(IEnumerable<BookExtractionDto> editions)
    {
        return editions.OrderByDescending(edition => edition.Language is "por" or "pt" or "pt-BR")
            .ThenByDescending(CountAvailableFields);
    }

    private static int CountAvailableFields(BookExtractionDto edition)
    {
        var textFields = new[]
        {
            edition.Isbn10, edition.Isbn13, edition.Description, edition.CoverImageSourceUrl, edition.Subtitle
        };
        var count = textFields.Count(value => !string.IsNullOrWhiteSpace(value));
        if (edition.PageCount.HasValue)
        {
            count++;
        }
        if (edition.PublishedDate.HasValue)
        {
            count++;
        }
        return count;
    }

    private async Task<AuthorExtractionDto?> ResolveEditionAuthor(BookExtractionDto edition, WorkExtractionDto work,
        CancellationToken cancellationToken)
    {
        var author = edition.Authors.FirstOrDefault() ?? work.Authors.First();
        if (!string.IsNullOrWhiteSpace(author.Name) || author.SourceId == null)
        {
            return author;
        }
        var matchingAuthor = work.Authors.FirstOrDefault(candidate =>
            candidate.SourceId == author.SourceId && !string.IsNullOrWhiteSpace(candidate.Name));
        return matchingAuthor ?? await openLibraryService.GetAuthorAsync(author.SourceId, cancellationToken);
    }
}

public sealed class GoogleBooksPersistenceDisabledException : Exception;
