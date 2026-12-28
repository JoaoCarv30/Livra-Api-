using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using System.Text;
using System.Text.RegularExpressions;
using Domain.Entities;
using Domain.Enums;
using Domain.Repositories;

namespace Domain.Services;

public enum FriendshipList { Friends, Sent, Received }

public sealed record SuggestedReader(Guid Id, string? Name, string? LastName, int MutualFriendCount,
    Guid? SentRequestId, Guid? ReceivedRequestId, bool CanSend);

public sealed record ReaderPage(int Total, List<SuggestedReader> Items);

public sealed class FriendshipService(IFriendshipRepository friendships, IRepository<User> users, TimeProvider clock)
{
    private static readonly Expression<Func<User, int>> ActivityScore = u =>
        u.Posts.Count + u.Comments.Count + (u.UserStreak == null ? 0 : u.UserStreak.CurrentStreak);

    private static readonly Expression<Func<Friendship, bool>> Accepted = f =>
        f.Status == FriendshipStatus.Accepted;

    internal static bool CanSend(Friendship? link, Guid actor, DateTime now) =>
        link == null || (link.Status == FriendshipStatus.Declined &&
            (link.RequesterId != actor || link.UpdatedAt <= now.AddHours(-24)));

    public async Task<ReaderPage> Discover(Guid actor, string? term, int offset, int limit, CancellationToken ct)
    {
        var page = await friendships.Discover(actor, DiscoveryScope(actor, term), ActivityScore, Accepted,
            offset, limit, ct);
        var now = clock.GetUtcNow().UtcDateTime;
        return new ReaderPage(page.Total, page.Items.Select(candidate =>
        {
            var (reader, mutual, link) = candidate;
            var pending = link is { Status: FriendshipStatus.Pending } ? link : null;
            return new SuggestedReader(reader.Id, reader.Name, reader.LastName, mutual,
                pending?.RequesterId == actor ? pending.Id : null,
                pending?.ReceiverId == actor ? pending.Id : null, CanSend(link, actor, now));
        }).ToList());
    }

    private static Expression<Func<User, bool>> DiscoveryScope(Guid actor, string? term)
    {
        string? pattern = null;
        if (!string.IsNullOrWhiteSpace(term))
        {
            var filter = term.Normalize(NormalizationForm.FormD).ToLowerInvariant()
                .Where(char.IsLetterOrDigit).ToArray();
            if (filter.Length == 0) return _ => false;

            // Only letters and digits from the input enter the pattern.
            pattern = string.Join("[- ._']*", filter.Select(c => c switch
            {
                'a' => "[aáàãâä]", 'e' => "[eéêèë]", 'i' => "[iíîìï]",
                'o' => "[oóôõòö]", 'u' => "[uúüùû]", 'c' => "[cç]", 'n' => "[nñ]",
                _ => c.ToString()
            }));
        }

        return u => u.Id != actor &&
            !u.SentFriendships.Any(f => f.ReceiverId == actor && f.Status == FriendshipStatus.Accepted) &&
            !u.ReceivedFriendships.Any(f => f.RequesterId == actor && f.Status == FriendshipStatus.Accepted) &&
            (pattern == null || Regex.IsMatch(((u.Name ?? "") + (u.LastName ?? "")).ToLower(), pattern));
    }

    public async Task<Guid> Send(Guid actor, Guid receiver, CancellationToken ct)
    {
        if (actor == receiver) throw new ValidationException("Você não pode adicionar a si mesmo.");
        if (!await users.Exists(u => u.Id == receiver, ct)) throw new ResourceNotFoundException();

        var link = await friendships.Between(actor, receiver, ct);
        if (link is null)
        {
            link = new Friendship { RequesterId = actor, ReceiverId = receiver };
            await friendships.Add(link, ct);
        }
        else
        {
            if (!CanSend(link, actor, clock.GetUtcNow().UtcDateTime))
                throw new ConflictException("Já existe uma amizade ou solicitação recente.");

            link.RequesterId = actor;
            link.ReceiverId = receiver;
            link.Status = FriendshipStatus.Pending;
            await friendships.Save(link, ct);
        }
        return link.Id;
    }

    public async Task Respond(Guid actor, Guid id, bool accept, CancellationToken ct)
    {
        var link = await friendships.Find(id, f => f.ReceiverId == actor && f.Status == FriendshipStatus.Pending, ct)
            ?? throw new ResourceNotFoundException();
        link.Status = accept ? FriendshipStatus.Accepted : FriendshipStatus.Declined;
        link.AcceptedAt = accept ? clock.GetUtcNow().UtcDateTime : null;
        await friendships.Save(link, ct);
    }

    public async Task Cancel(Guid actor, Guid id, CancellationToken ct)
    {
        var link = await friendships.Find(id, f => f.RequesterId == actor && f.Status == FriendshipStatus.Pending, ct)
            ?? throw new ResourceNotFoundException();
        await friendships.Delete(link, ct);
    }

    public async Task Remove(Guid actor, Guid other, CancellationToken ct)
    {
        var link = await friendships.Between(actor, other, ct);
        if (link?.Status != FriendshipStatus.Accepted) throw new ResourceNotFoundException();
        await friendships.Delete(link, ct);
    }

    public Task<List<FriendshipSummary>> List(Guid actor, FriendshipList list, int offset, int limit, CancellationToken ct)
    {
        Expression<Func<Friendship, bool>> scope = list switch
        {
            FriendshipList.Sent => f => f.RequesterId == actor && f.Status == FriendshipStatus.Pending,
            FriendshipList.Received => f => f.ReceiverId == actor && f.Status == FriendshipStatus.Pending,
            FriendshipList.Friends => f => f.Status == FriendshipStatus.Accepted &&
                (f.RequesterId == actor || f.ReceiverId == actor),
            _ => throw new ArgumentOutOfRangeException(nameof(list))
        };

        return friendships.ListFor(actor, scope, offset, limit, ct);
    }

    public Task<List<ReaderSummary>> Search(Guid actor, string term, int offset, int limit, CancellationToken ct)
    {
        var search = term.Trim().ToLowerInvariant();
        return friendships.Search(u => u.Id != actor &&
            ((u.Name ?? "") + " " + (u.LastName ?? "")).ToLower().Contains(search), offset, limit, ct);
    }
}
