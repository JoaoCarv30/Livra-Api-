using System.Linq.Expressions;
using Domain.Entities;

namespace Domain.Repositories;

public sealed record ReaderStats(ReaderSummary Reader, int BooksRead, int FriendCount, int CurrentStreak);
public sealed record ReaderReview(CommunityBook Book, decimal? Rating, string? Content, bool HasSpoiler,
    DateTime CreatedAt);

public interface IReaderProfileRepository
{
    Task<ReaderStats?> Stats(Guid id, Expression<Func<User, ReaderStats>> projection, CancellationToken ct);
    Task<ReaderReview?> LatestReview(Guid id, Expression<Func<BookAvaliation, bool>> visible, CancellationToken ct);
    Task<ReaderReview?> LatestPost(Guid id, Expression<Func<Post, bool>> scope, CancellationToken ct);
}
