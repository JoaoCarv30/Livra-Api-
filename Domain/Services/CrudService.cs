using System.Linq.Expressions;
using Domain.Entities;
using Domain.Repositories;
using Domain.Validators;

namespace Domain.Services;

public abstract class CrudService<T>(IRepository<T> repository, IValidator<T> validator) where T : class, IEntity, new()
{
    protected virtual Expression<Func<T, bool>> ReadScope(Guid actor) => x => true;
    protected virtual Expression<Func<T, bool>> WriteScope(Guid actor) => ReadScope(actor);
    protected virtual void Prepare(T item, Guid actor, bool creating) { }
    protected virtual void BeforeDelete(T item) { }

    public Task<IReadOnlyList<T>> List(Guid actor, int offset, int limit, CancellationToken ct) =>
        repository.List(ReadScope(actor), offset, limit, ct);

    private async Task<T> Find(Guid id, Expression<Func<T, bool>> scope, CancellationToken ct) =>
        await repository.Find(id, scope, ct) ?? throw new ResourceNotFoundException();

    public Task<T> Get(Guid actor, Guid id, CancellationToken ct) => Find(id, ReadScope(actor), ct);

    public async Task<T> Create(Guid actor, Action<T> map, CancellationToken ct)
    {
        var item = new T { Id = Guid.NewGuid() };
        map(item);
        Prepare(item, actor, true);
        await validator.Validate(item, actor, ct);
        await repository.Add(item, ct);
        return item;
    }

    public async Task Update(Guid actor, Guid id, Action<T> map, CancellationToken ct)
    {
        var item = await Find(id, WriteScope(actor), ct);
        map(item);
        Prepare(item, actor, false);
        await validator.Validate(item, actor, ct);
        await repository.Save(item, ct);
    }

    public async Task Delete(Guid actor, Guid id, CancellationToken ct)
    {
        var item = await Find(id, WriteScope(actor), ct);
        BeforeDelete(item);
        await repository.Delete(item, ct);
    }
}

public sealed class ResourceNotFoundException : Exception;
