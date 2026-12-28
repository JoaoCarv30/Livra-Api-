using Domain.Entities;

namespace Domain.Repositories;

public record ReaderSummary(Guid Id, string? Name, string? LastName);
public record FriendshipSummary(Guid Id, ReaderSummary User, DateTime UpdatedAt, DateTime? AcceptedAt);
public enum FriendshipList { Friends, Sent, Received }

public interface IFriendshipRepository : IRepository<Friendship>
{
    Task<Friendship?> Between(Guid actor, Guid other, CancellationToken ct);
    Task<List<FriendshipSummary>> ListFor(Guid actor, FriendshipList list, int offset, int limit, CancellationToken ct);
    Task<List<ReaderSummary>> Search(Guid actor, string term, int offset, int limit, CancellationToken ct);
}
