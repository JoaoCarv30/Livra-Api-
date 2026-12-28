using System.Linq.Expressions;
using Domain.Entities;

namespace Domain.Repositories;

public record ReaderSummary(Guid Id, string? Name, string? LastName);
public record FriendshipSummary(Guid Id, ReaderSummary User, DateTime UpdatedAt, DateTime? AcceptedAt);
public sealed record ReaderCandidate(ReaderSummary User, int MutualFriendCount, Friendship? Link);
public sealed record CandidatePage(int Total, List<ReaderCandidate> Items);

public interface IFriendshipRepository : IRepository<Friendship>
{
    Task<Friendship?> Between(Guid actor, Guid other, CancellationToken ct);
    Task<List<FriendshipSummary>> ListFor(Guid actor, Expression<Func<Friendship, bool>> scope,
        int offset, int limit, CancellationToken ct);
    Task<List<ReaderSummary>> Search(Expression<Func<User, bool>> scope, int offset, int limit, CancellationToken ct);
    Task<CandidatePage> Discover(Guid actor, Expression<Func<User, bool>> scope,
        Expression<Func<User, int>> score, Expression<Func<Friendship, bool>> accepted,
        int offset, int limit, CancellationToken ct);
}
