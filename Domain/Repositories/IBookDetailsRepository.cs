using Domain.Enums;

namespace Domain.Repositories;

public sealed record BookReadingProgress(Guid UserBookId, ReadingStatus ReadingStatus, int PagesRead);

public sealed record BookReview(Guid Id, string? ReviewerName, string? ReviewerLastName, int Rating,
    string? Comment, DateTime CreatedAt, bool HasSpoiler, BookAvaliationAudience Audience);

public sealed record BookDetails(Guid Id, string Title, string Author, string? Description,
    string? CoverImageSourceUrl, string? CoverImageObjectKey, int? TotalPages, decimal? AverageRating,
    BookReadingProgress? Reading, IReadOnlyList<BookReview> Reviews);

public sealed record DiscoverBook(Guid Id, string Title, string Author, string? CoverImageSourceUrl,
    string? CoverImageObjectKey);

public interface IBookDetailsRepository
{
    Task<IReadOnlyList<DiscoverBook>> Discover(Guid userId, string? title, int offset, int limit,
        CancellationToken cancellationToken);

    Task<BookDetails?> GetDetails(Guid bookId, Guid userId, CancellationToken cancellationToken);
}
