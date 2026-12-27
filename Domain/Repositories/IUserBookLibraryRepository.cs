using Domain.Enums;

namespace Domain.Repositories;

public sealed record UserBookLibraryEntry(Guid Id, Guid BookId, string BookTitle, string Author,
    ReadingStatus ReadingStatus, int PagesRead, int? TotalPages, string? CoverImageSourceUrl,
    string? CoverImageObjectKey);

public interface IUserBookLibraryRepository
{
    Task<IReadOnlyList<UserBookLibraryEntry>> Filter(Guid userId, string? search,
        ReadingStatus? readingStatus, int offset, int limit, CancellationToken cancellationToken);
}
