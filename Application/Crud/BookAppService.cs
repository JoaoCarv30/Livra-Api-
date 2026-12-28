using System.ComponentModel.DataAnnotations;
using Domain.Entities;
using Domain.Enums;
using Domain.Services;

namespace Application.Crud;

public sealed record BookInput(
    Guid AuthorId,
    Guid PublisherId,
    [Required] string Title,
    string? Subtitle,
    string? Description,
    string? Isbn10,
    string? Isbn13,
    string? CoverImageObjectKey,
    string? CoverImageSourceUrl,
    int? PageCount,
    DateOnly? PublishedDate,
    string? Language,
    string? SourceId = null,
    SourceEnum Source = SourceEnum.Manual);

public sealed record BookDto(
    Guid Id,
    Guid AuthorId,
    Guid PublisherId,
    string Title,
    string? Subtitle,
    string? Description,
    string? Isbn10,
    string? Isbn13,
    string? CoverImageObjectKey,
    string? CoverImageSourceUrl,
    int? PageCount,
    DateOnly? PublishedDate,
    string? Language,
    DateTime CreatedAt,
    string? SourceId,
    SourceEnum Source,
    decimal? AverageRating);

public sealed record BookReviewDto(Guid Id, string ReviewerName, int Rating, string? Comment, DateTime CreatedAt,
    bool HasSpoiler, BookAvaliationAudience Audience);

public sealed record BookDetailsDto(Guid Id, string Title, string Author, string? Description,
    string? CoverImageSourceUrl, string? CoverImageObjectKey, int? TotalPages, decimal? AverageRating,
    Guid? UserBookId, ReadingStatus? ReadingStatus, int? PagesRead, int? ProgressPercentage,
    IReadOnlyList<BookReviewDto> Reviews);

public sealed record DiscoverBookDto(Guid Id, string Title, string Author, string? CoverImageSourceUrl,
    string? CoverImageObjectKey);

public sealed class BookAppService(BookService service, BookLookupService bookLookupService)
    : CrudAppService<Book, BookInput, BookDto>(service)
{
    public async Task<IReadOnlyList<DiscoverBookDto>> Discover(Guid actor, string? title, int offset, int limit,
        CancellationToken cancellationToken)
    {
        var books = await service.Discover(actor, title, offset, limit, cancellationToken);
        return books.Select(book => new DiscoverBookDto(book.Id, book.Title, book.Author,
            book.CoverImageSourceUrl, book.CoverImageObjectKey)).ToList();
    }

    public async Task<BookDetailsDto> GetDetails(Guid actor, Guid bookId, CancellationToken cancellationToken)
    {
        var book = await service.GetDetails(actor, bookId, cancellationToken);
        var reading = book.Reading;
        var progress = reading is null ? null : ReadingProgress.Calculate(reading.PagesRead, book.TotalPages);
        var reviews = book.Reviews.Select(review =>
        {
            var name = string.Join(" ", new[] { review.ReviewerName?.Trim(), review.ReviewerLastName?.Trim() }
                .Where(part => !string.IsNullOrEmpty(part)));
            return new BookReviewDto(review.Id, name.Length == 0 ? "Leitor" : name,
                review.Rating, review.Comment, review.CreatedAt, review.HasSpoiler, review.Audience);
        }).ToList();

        return new BookDetailsDto(book.Id, book.Title, book.Author, book.Description, book.CoverImageSourceUrl,
            book.CoverImageObjectKey, book.TotalPages, book.AverageRating, reading?.UserBookId,
            reading?.ReadingStatus, reading?.PagesRead, progress, reviews);
    }

    public async Task<BookDto> GetByName(Guid actor, string name,
        CancellationToken cancellationToken, string? isbn = null)
    {
        var book = await bookLookupService.GetByName(actor, name.Trim(), cancellationToken, isbn);
        return ToDto(book);
    }

    protected override BookDto ToDto(Book item)
    {
        return new BookDto(
            item.Id, item.AuthorId, item.PublisherId, item.Title, item.Subtitle,
            item.Description, item.Isbn10, item.Isbn13, item.CoverImageObjectKey, item.CoverImageSourceUrl,
            item.PageCount, item.PublishedDate, item.Language,
            item.CreatedAt, item.SourceId, item.Source, item.AverageRating);
    }

    protected override void Apply(BookInput input, Book item, bool creating)
    {
        item.AuthorId = input.AuthorId;
        item.PublisherId = input.PublisherId;
        item.Title = input.Title.Trim();
        item.Subtitle = input.Subtitle?.Trim();
        item.Description = input.Description?.Trim();
        item.Isbn10 = input.Isbn10?.Trim();
        item.Isbn13 = input.Isbn13?.Trim();
        item.CoverImageObjectKey = input.CoverImageObjectKey?.Trim();
        item.CoverImageSourceUrl = input.CoverImageSourceUrl?.Trim();
        item.PageCount = input.PageCount;
        item.PublishedDate = input.PublishedDate;
        item.Language = input.Language?.Trim();
        item.SourceId = input.SourceId?.Trim();
        item.Source = input.Source;
    }
}
