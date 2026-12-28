using System.ComponentModel.DataAnnotations;
using Domain.Entities;
using Domain.Enums;
using Domain.Repositories;
using Domain.Services;

namespace Application.Services;

public sealed class FriendshipAppService(IFriendshipRepository friendships, IRepository<User> users)
{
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
            if (link.Status != FriendshipStatus.Declined ||
                (link.RequesterId == actor && link.UpdatedAt > DateTime.UtcNow.AddHours(-24)))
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
        link.AcceptedAt = accept ? DateTime.UtcNow : null;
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
        => friendships.ListFor(actor, list, offset, limit, ct);

    public Task<List<ReaderSummary>> Search(Guid actor, string term, int offset, int limit, CancellationToken ct)
        => friendships.Search(actor, term, offset, limit, ct);
}
