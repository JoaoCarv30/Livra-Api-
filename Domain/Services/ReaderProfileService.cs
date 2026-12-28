using Domain.Entities;
using Domain.Enums;
using Domain.Repositories;

namespace Domain.Services;

public sealed record ReaderRelationship(bool IsSelf, bool IsFriend, bool CanSend, Guid? SentRequestId,
    Guid? ReceivedRequestId);
public sealed record ReaderProfile(ReaderStats Stats, ReaderRelationship Relationship, CurrentReading? Reading,
    ReaderReview? RecentReview);

public sealed class ReaderProfileService(IReaderProfileRepository profiles, IFriendshipRepository friendships,
    IHomeRepository home, TimeProvider clock)
{
    public async Task<ReaderProfile> Get(Guid actor, Guid id, CancellationToken ct)
    {
        var stats = await profiles.Stats(id, u => new ReaderStats(
            new ReaderSummary(u.Id, u.Name, u.LastName),
            u.UserBooks.Count(b => b.ReadingStatus == ReadingStatus.Finished),
            u.SentFriendships.Count(f => f.Status == FriendshipStatus.Accepted) +
            u.ReceivedFriendships.Count(f => f.Status == FriendshipStatus.Accepted),
            u.UserStreak == null ? 0 : u.UserStreak.CurrentStreak), ct) ?? throw new ResourceNotFoundException();

        var self = actor == id;
        var link = self ? null : await friendships.Between(actor, id, ct);
        var friend = link?.Status == FriendshipStatus.Accepted;
        var pending = link is { Status: FriendshipStatus.Pending } ? link : null;
        var now = clock.GetUtcNow().UtcDateTime;
        var relationship = new ReaderRelationship(self, friend, !self && FriendshipService.CanSend(link, actor, now),
            pending?.RequesterId == actor ? pending.Id : null, pending?.ReceiverId == actor ? pending.Id : null);

        var reading = self || friend ? await home.GetCurrentReading(id, now, ct) : null;
        var review = await profiles.LatestReview(id, BookAvaliation.VisibleTo(actor), ct);
        var post = await profiles.LatestPost(id, p => p.Type == PostType.Review, ct);
        if (review == null || post?.CreatedAt > review.CreatedAt) review = post;
        return new ReaderProfile(stats, relationship, reading, review);
    }
}
