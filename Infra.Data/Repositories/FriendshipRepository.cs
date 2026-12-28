using Domain.Entities;
using Domain.Enums;
using Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Infra.Data.Repositories;

public sealed class FriendshipRepository(BaseContext db) : Repository<Friendship>(db), IFriendshipRepository
{
    private readonly DbSet<Friendship> links = db.Friendships;
    private readonly DbSet<User> users = db.Users;

    public Task<Friendship?> Between(Guid actor, Guid other, CancellationToken ct) =>
        links.SingleOrDefaultAsync(f =>
            (f.RequesterId == actor && f.ReceiverId == other) ||
            (f.RequesterId == other && f.ReceiverId == actor), ct);

    public Task<List<FriendshipSummary>> ListFor(Guid actor, FriendshipList list, int offset, int limit, CancellationToken ct)
    {
        var query = links.AsNoTracking();
        query = list switch
        {
            FriendshipList.Sent => query.Where(f => f.RequesterId == actor && f.Status == FriendshipStatus.Pending),
            FriendshipList.Received => query.Where(f => f.ReceiverId == actor && f.Status == FriendshipStatus.Pending),
            FriendshipList.Friends => query.Where(f => f.Status == FriendshipStatus.Accepted &&
                (f.RequesterId == actor || f.ReceiverId == actor)),
            _ => throw new ArgumentOutOfRangeException(nameof(list))
        };

        return query.OrderByDescending(f => f.UpdatedAt).ThenBy(f => f.Id).Skip(offset).Take(limit)
            .Select(f => new FriendshipSummary(f.Id, f.RequesterId == actor
                ? new ReaderSummary(f.ReceiverId, f.Receiver.Name, f.Receiver.LastName)
                : new ReaderSummary(f.RequesterId, f.Requester.Name, f.Requester.LastName),
                f.UpdatedAt, f.AcceptedAt)).ToListAsync(ct);
    }

    public Task<List<ReaderSummary>> Search(Guid actor, string term, int offset, int limit, CancellationToken ct)
    {
        var search = term.Trim().ToLowerInvariant();
        return users.Where(u => u.Id != actor &&
                ((u.Name ?? "") + " " + (u.LastName ?? "")).ToLower().Contains(search))
            .OrderBy(u => u.Name).ThenBy(u => u.LastName).ThenBy(u => u.Id)
            .Skip(offset).Take(limit).Select(u => new ReaderSummary(u.Id, u.Name, u.LastName)).ToListAsync(ct);
    }
}
