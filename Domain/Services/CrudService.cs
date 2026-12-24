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

    protected async Task<T?> FindFirst(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken)
    {
        var matches = await repository.List(predicate, 0, 1, cancellationToken);
        return matches.FirstOrDefault();
    }

    private async Task<T> PrepareCreation(Guid actor, Action<T> populate, CancellationToken cancellationToken)
    {
        var entity = new T { Id = Guid.NewGuid() };
        populate(entity);
        Prepare(entity, actor, true);
        await validator.Validate(entity, actor, cancellationToken);
        return entity;
    }

    protected async Task<T> StageCreation(Guid actor, Action<T> populate, CancellationToken cancellationToken)
    {
        var entity = await PrepareCreation(actor, populate, cancellationToken);
        repository.StageCreation(entity);
        return entity;
    }

    public async Task<T> Create(Guid actor, Action<T> populate, CancellationToken cancellationToken)
    {
        var entity = await PrepareCreation(actor, populate, cancellationToken);
        await repository.Add(entity, cancellationToken);
        return entity;
    }

    public async Task Update(Guid actor, Guid id, Action<T> populate, CancellationToken cancellationToken)
    {
        await UpdateIfChanged(actor, id, entity =>
        {
            populate(entity);
            return true;
        }, cancellationToken);
    }

    public async Task<T> UpdateIfChanged(Guid actor, Guid id, Func<T, bool> applyChanges,
        CancellationToken cancellationToken)
    {
        var entity = await Find(id, WriteScope(actor), cancellationToken);
        if (!applyChanges(entity))
        {
            return entity;
        }

        Prepare(entity, actor, false);
        await validator.Validate(entity, actor, cancellationToken);
        await repository.Save(entity, cancellationToken);
        return entity;
    }

    public async Task Delete(Guid actor, Guid id, CancellationToken ct)
    {
        var item = await Find(id, WriteScope(actor), ct);
        BeforeDelete(item);
        await repository.Delete(item, ct);
    }
}

public sealed class ResourceNotFoundException : Exception;
