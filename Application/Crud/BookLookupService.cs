using Domain.Entities;
using Domain.Enums;
using Domain.Repositories;
using Domain.Services;
using Integration.BookExtractor.Interfaces;
using Integration.BookExtractor.Models.Common;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace Application.Crud;

public sealed class BookLookupService(
    BookService bookService,
    AuthorService authorService,
    PublisherService publisherService,
    IOpenLibraryService openLibraryService,
    IMemoryCache cache,
    ILogger<BookLookupService> logger)
{
    private const SourceEnum Source = SourceEnum.OpenLibrary;
    private static readonly SemaphoreSlim SaveGate = new(1, 1);

    public async Task<Book> GetByName(Guid actor, string name, CancellationToken cancellationToken)
    {
        var localBook = await bookService.FindByTitle(name, cancellationToken);
        if (localBook != null)
        {
            return await CompleteMissingDetails(actor, localBook, cancellationToken);
        }

        var results = await openLibraryService.SearchByTitleAsync(name, cancellationToken: cancellationToken);
        var work = results.Items.FirstOrDefault(candidateWork => string.Equals(candidateWork.Title?.Trim(), name, StringComparison.OrdinalIgnoreCase))
            ?? throw new ResourceNotFoundException();

        var details = await openLibraryService.GetWorkAsync(work.SourceId, cancellationToken);
        if (details != null)
        {
            work = details with { Authors = work.Authors.Count > 0 ? work.Authors : details.Authors };
        }

        var editions = await openLibraryService.GetEditionsAsync(work.SourceId, limit: 100, cancellationToken: cancellationToken);
        var edition = editions.Items.Where(candidateEdition =>
            (string.IsNullOrWhiteSpace(candidateEdition.Title) || string.Equals(candidateEdition.Title.Trim(), name, StringComparison.OrdinalIgnoreCase)) &&
            candidateEdition.Publishers.Count > 0 && (candidateEdition.Authors.Count > 0 || work.Authors.Count > 0))
            .OrderByDescending(candidateEdition => candidateEdition.Language is "por" or "pt" or "pt-BR")
            .ThenByDescending(CountAvailableFields)
            .FirstOrDefault()
            ?? throw new ResourceNotFoundException();

        var author = await ResolveEditionAuthor(edition, work, cancellationToken);
        if (string.IsNullOrWhiteSpace(author?.Name))
        {
            throw new ResourceNotFoundException();
        }

        // As consultas externas ficam fora da seção crítica.
        await SaveGate.WaitAsync(cancellationToken);
        try
        {
            var existingBook = await bookService.FindByTitle(name, cancellationToken)
                ?? await bookService.FindBySource(Source, edition.SourceId, cancellationToken);
            if (existingBook != null)
            {
                return existingBook;
            }

            var book = await CreateBookWithRelatedRecords(actor, work, edition, author, cancellationToken);
            MarkBookAsChecked(book);
            return book;
        }
        finally
        {
            SaveGate.Release();
        }
    }

    private async Task<Book> CreateBookWithRelatedRecords(Guid actor, WorkExtractionDto work,
        BookExtractionDto edition, AuthorExtractionDto author, CancellationToken cancellationToken)
    {
        var bookAuthor = await authorService.FindOrStageForBook(actor, author.Name!, author.Biography,
            Source, author.SourceId, cancellationToken);

        var publisher = edition.Publishers[0];
        var bookPublisher = await publisherService.FindOrStageForBook(actor, publisher.Name,
            Source, publisher.SourceId, cancellationToken);

        // A inclusão do livro confirma também o autor e a editora no mesmo SaveChanges.
        return await bookService.Create(actor, book =>
        {
            book.Title = string.IsNullOrWhiteSpace(edition.Title) ? work.Title!.Trim() : edition.Title.Trim();
            book.Source = Source;
            book.SourceId = edition.SourceId;
            book.AuthorId = bookAuthor.Id;
            book.PublisherId = bookPublisher.Id;
            FillMissingFields(book, edition, work);
        }, cancellationToken);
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

    private static bool NeedsDetails(Book book)
    {
        return string.IsNullOrWhiteSpace(book.Description) || string.IsNullOrWhiteSpace(book.CoverImageSourceUrl) ||
            string.IsNullOrWhiteSpace(book.Language) || string.IsNullOrWhiteSpace(book.Isbn10) ||
            string.IsNullOrWhiteSpace(book.Isbn13) || string.IsNullOrWhiteSpace(book.Subtitle) ||
            book.PageCount == null || book.PublishedDate == null;
    }

    // Algumas edições não possuem subtítulo, ambos os ISBNs ou data completa.
    private void MarkBookAsChecked(Book book)
    {
        if (NeedsDetails(book))
        {
            cache.Set((Source, book.Id), true, TimeSpan.FromHours(6));
        }
    }

    private async Task<Book> CompleteMissingDetails(Guid actor, Book localBook, CancellationToken cancellationToken)
    {
        if (!NeedsDetails(localBook) || cache.TryGetValue((Source, localBook.Id), out _))
        {
            return localBook;
        }

        BookExtractionDto? edition = null;
        WorkExtractionDto? work = null;
        try
        {
            if (localBook.Source == Source && !string.IsNullOrWhiteSpace(localBook.SourceId))
            {
                edition = await openLibraryService.GetEditionAsync(localBook.SourceId, cancellationToken);
            }
            else if (!string.IsNullOrWhiteSpace(localBook.Isbn13) || !string.IsNullOrWhiteSpace(localBook.Isbn10))
            {
                var isbn = string.IsNullOrWhiteSpace(localBook.Isbn13) ? localBook.Isbn10! : localBook.Isbn13;
                edition = await openLibraryService.GetByIsbnAsync(isbn, cancellationToken);
            }

            if (string.IsNullOrWhiteSpace(localBook.Description) || string.IsNullOrWhiteSpace(localBook.CoverImageSourceUrl))
            {
                var workId = edition?.WorkId ?? await FindWorkId(actor, localBook, cancellationToken);
                if (!string.IsNullOrWhiteSpace(workId))
                {
                    work = await openLibraryService.GetWorkAsync(workId, cancellationToken);
                }
            }
        }
        catch (Exception exception) when (exception is HttpRequestException or TimeoutException or InvalidDataException)
        {
            logger.LogWarning(exception, "Não foi possível completar o livro {BookId}", localBook.Id);
            return localBook;
        }

        await SaveGate.WaitAsync(cancellationToken);
        try
        {
            var book = await bookService.UpdateIfChanged(actor, localBook.Id, currentBook =>
            {
                if (currentBook.Source != localBook.Source || currentBook.SourceId != localBook.SourceId ||
                    currentBook.Title != localBook.Title || currentBook.AuthorId != localBook.AuthorId ||
                    currentBook.Isbn10 != localBook.Isbn10 || currentBook.Isbn13 != localBook.Isbn13)
                {
                    return false;
                }

                return FillMissingFields(currentBook, edition, work);
            }, cancellationToken);

            MarkBookAsChecked(book);
            return book;
        }
        finally
        {
            SaveGate.Release();
        }
    }

    private async Task<string?> FindWorkId(Guid actor, Book book, CancellationToken cancellationToken)
    {
        var author = await authorService.Get(actor, book.AuthorId, cancellationToken);
        var results = await openLibraryService.SearchByTitleAsync(book.Title, cancellationToken: cancellationToken);
        foreach (var candidateWork in results.Items)
        {
            var sameTitle = string.Equals(candidateWork.Title?.Trim(), book.Title.Trim(), StringComparison.OrdinalIgnoreCase);
            if (sameTitle && candidateWork.Authors.Any(candidate => MatchesAuthor(author, candidate)))
            {
                return candidateWork.SourceId;
            }
        }

        return null;
    }

    private static bool MatchesAuthor(Author author, AuthorExtractionDto candidate)
    {
        if (author.Source == Source && !string.IsNullOrWhiteSpace(author.SourceId) &&
            !string.IsNullOrWhiteSpace(candidate.SourceId))
        {
            return candidate.SourceId == author.SourceId;
        }

        return string.Equals(candidate.Name?.Trim(), author.Name.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    private static bool FillMissingFields(Book book, BookExtractionDto? edition, WorkExtractionDto? work)
    {
        var changed = false;
        string? FillMissingText(string? current, string? candidate)
        {
            if (!string.IsNullOrWhiteSpace(current) || string.IsNullOrWhiteSpace(candidate))
            {
                return current;
            }
            changed = true;
            return candidate;
        }

        var description = string.IsNullOrWhiteSpace(edition?.Description) ? work?.Description : edition.Description;
        book.Description = FillMissingText(book.Description, description);

        var cover = edition?.CoverImageSourceUrl;
        if (string.IsNullOrWhiteSpace(cover) || cover.Contains("/b/isbn/"))
        {
            cover = work?.CoverImageSourceUrl ?? cover;
        }
        book.CoverImageSourceUrl = FillMissingText(book.CoverImageSourceUrl, cover);
        book.Subtitle = FillMissingText(book.Subtitle, edition?.Subtitle);
        book.Language = FillMissingText(book.Language, edition?.Language);
        book.Isbn10 = FillMissingText(book.Isbn10, edition?.Isbn10);
        book.Isbn13 = FillMissingText(book.Isbn13, edition?.Isbn13);
        if (book.PageCount == null && edition?.PageCount != null)
        {
            book.PageCount = edition.PageCount;
            changed = true;
        }
        if (book.PublishedDate == null && edition?.PublishedDate != null)
        {
            book.PublishedDate = edition.PublishedDate;
            changed = true;
        }
        return changed;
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
