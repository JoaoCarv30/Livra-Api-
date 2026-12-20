using Domain.Entities;
using Domain.Services;

namespace Application.Crud;

public abstract class CrudAppService<T, TInput, TOutput>(CrudService<T> service) where T : class, IEntity, new()
{
    protected abstract TOutput ToDto(T item);
    protected abstract void Apply(TInput input, T item, bool creating);

    public async Task<IEnumerable<TOutput>> List(Guid actor, int offset, int limit, CancellationToken ct) =>
        (await service.List(actor, offset, limit, ct)).Select(ToDto);

    public async Task<TOutput> Get(Guid actor, Guid id, CancellationToken ct) =>
        ToDto(await service.Get(actor, id, ct));

    public async Task<(Guid Id, TOutput Body)> Create(Guid actor, TInput input, CancellationToken ct)
    {
        var item = await service.Create(actor, x => Apply(input, x, true), ct);
        return (item.Id, ToDto(item));
    }

    public Task Update(Guid actor, Guid id, TInput input, CancellationToken ct) =>
        service.Update(actor, id, x => Apply(input, x, false), ct);

    public Task Delete(Guid actor, Guid id, CancellationToken ct) => service.Delete(actor, id, ct);
}
