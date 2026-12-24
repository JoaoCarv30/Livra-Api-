using System.Linq.Expressions;
using Domain.Entities;

namespace Domain.Repositories;

public interface IRepository<T> where T : class, IEntity
{
    Task<T?> Find(Guid id, Expression<Func<T, bool>> scope, CancellationToken ct);
    Task<IReadOnlyList<T>> List(Expression<Func<T, bool>> scope, int offset, int limit, CancellationToken ct);
    Task<bool> Exists(Expression<Func<T, bool>> predicate, CancellationToken ct);
    void StageCreation(T item);
    Task<bool> ExistsIncludingPending(Guid id, CancellationToken cancellationToken);
    Task Add(T item, CancellationToken ct);
    Task Save(T item, CancellationToken ct);
    Task Delete(T item, CancellationToken ct);
}

public sealed class ConflictException(string message) : Exception(message);
