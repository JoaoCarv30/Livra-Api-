using Domain.Repositories;
using Domain.Services;

namespace Application.Services;

public sealed class FriendshipAppService(FriendshipService service)
{
    public Task<ReaderPage> Discover(Guid actor, string? term, int offset, int limit, CancellationToken ct)
        => service.Discover(actor, term, offset, limit, ct);

    public Task<Guid> Send(Guid actor, Guid receiver, CancellationToken ct)
        => service.Send(actor, receiver, ct);

    public Task Respond(Guid actor, Guid id, bool accept, CancellationToken ct)
        => service.Respond(actor, id, accept, ct);

    public Task Cancel(Guid actor, Guid id, CancellationToken ct)
        => service.Cancel(actor, id, ct);

    public Task Remove(Guid actor, Guid other, CancellationToken ct)
        => service.Remove(actor, other, ct);

    public Task<List<FriendshipSummary>> List(Guid actor, FriendshipList list, int offset, int limit, CancellationToken ct)
        => service.List(actor, list, offset, limit, ct);

    public Task<List<ReaderSummary>> Search(Guid actor, string term, int offset, int limit, CancellationToken ct)
        => service.Search(actor, term, offset, limit, ct);
}
