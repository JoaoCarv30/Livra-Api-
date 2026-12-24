using System.Linq.Expressions;
using Domain.Entities;
using Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Infra.Data.Repositories;

public class Repository<T>(BaseContext db) : IRepository<T> where T : class, IEntity
{
    private readonly DbSet<T> items = db.Set<T>();

    public Task<T?> Find(Guid id, Expression<Func<T, bool>> scope, CancellationToken ct) =>
        items.Where(scope).SingleOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<T>> List(Expression<Func<T, bool>> scope, int offset, int limit, CancellationToken ct) =>
        await items.AsNoTracking().Where(scope).OrderBy(x => x.Id).Skip(offset).Take(limit).ToListAsync(ct);

    public Task<bool> Exists(Expression<Func<T, bool>> predicate, CancellationToken ct) =>
        items.AnyAsync(predicate, ct);

    public void StageCreation(T item)
    {
        items.Add(item);
    }

    public async Task<bool> ExistsIncludingPending(Guid id, CancellationToken cancellationToken)
    {
        var entity = await items.FindAsync([id], cancellationToken);
        return entity != null && db.Entry(entity).State != EntityState.Deleted;
    }

    public Task Add(T item, CancellationToken ct)
    {
        StageCreation(item);
        return Save(item, ct);
    }

    public Task Delete(T item, CancellationToken ct)
    {
        items.Remove(item);
        return Save(item, ct);
    }

    public async Task Save(T item, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("O registro foi alterado ou excluído.");
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.ForeignKeyViolation or PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflictException("Há registros vinculados ou uma chave duplicada.");
        }
    }
}
