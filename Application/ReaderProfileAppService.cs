using Domain.Repositories;
using Domain.Services;

namespace Application.Services;

public sealed record ProfileReadingDto(CommunityBook Book, int? ProgressPercentage);
public sealed record ReaderProfileDto(CommunityUserDto User, int BooksRead, int FriendCount, int CurrentStreak,
    ReaderRelationship Relationship, ProfileReadingDto? CurrentReading, ReaderReview? RecentReview);

public sealed class ReaderProfileAppService(ReaderProfileService service)
{
    public async Task<ReaderProfileDto> Get(Guid actor, Guid id, CancellationToken ct)
    {
        var (stats, relationship, reading, review) = await service.Get(actor, id, ct);
        var current = reading == null ? null : new ProfileReadingDto(
            new CommunityBook(reading.BookId, reading.Title, reading.AuthorName,
                reading.CoverImageSourceUrl, reading.CoverImageObjectKey), reading.ProgressPercentage);
        return new ReaderProfileDto(CommunityAppService.DisplayUser(stats.Reader), stats.BooksRead,
            stats.FriendCount, stats.CurrentStreak, relationship, current, review);
    }
}
