using System.Linq.Expressions;
using Domain.Entities;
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

    public Task<List<FriendshipSummary>> ListFor(Guid actor, Expression<Func<Friendship, bool>> scope,
        int offset, int limit, CancellationToken ct) =>
        links.AsNoTracking().Where(scope)
            .OrderByDescending(f => f.UpdatedAt).ThenBy(f => f.Id).Skip(offset).Take(limit)
            .Select(f => new FriendshipSummary(f.Id, f.RequesterId == actor
                ? new ReaderSummary(f.ReceiverId, f.Receiver.Name, f.Receiver.LastName)
                : new ReaderSummary(f.RequesterId, f.Requester.Name, f.Requester.LastName),
                f.UpdatedAt, f.AcceptedAt)).ToListAsync(ct);

    public Task<List<ReaderSummary>> Search(Expression<Func<User, bool>> scope, int offset, int limit,
        CancellationToken ct) =>
        users.AsNoTracking().Where(scope)
            .OrderBy(u => u.Name).ThenBy(u => u.LastName).ThenBy(u => u.Id)
            .Skip(offset).Take(limit).Select(u => new ReaderSummary(u.Id, u.Name, u.LastName)).ToListAsync(ct);

    public async Task<CandidatePage> Discover(Guid actor, Expression<Func<User, bool>> scope,
        Expression<Func<User, int>> score, Expression<Func<Friendship, bool>> accepted,
        int offset, int limit, CancellationToken ct)
    {
        var candidates = users.AsNoTracking().Where(scope);
        var total = await candidates.CountAsync(ct);
        if (offset >= total) return new CandidatePage(total, []);

        var mine = links.Where(f => f.RequesterId == actor || f.ReceiverId == actor);
        var friends = mine.Where(accepted).Select(f => f.RequesterId == actor ? f.ReceiverId : f.RequesterId);
        var connections = links.Where(accepted);
        var page = await candidates.OrderByDescending(score)
            .ThenBy(u => u.Name).ThenBy(u => u.LastName).ThenBy(u => u.Id)
            .Skip(offset).Take(limit)
            .Select(u => new ReaderCandidate(new ReaderSummary(u.Id, u.Name, u.LastName),
                connections.Count(f => (f.RequesterId == u.Id && friends.Contains(f.ReceiverId)) ||
                    (f.ReceiverId == u.Id && friends.Contains(f.RequesterId))),
                mine.FirstOrDefault(f => f.RequesterId == u.Id || f.ReceiverId == u.Id)))
            .ToListAsync(ct);
        return new CandidatePage(total, page);
    }
}
