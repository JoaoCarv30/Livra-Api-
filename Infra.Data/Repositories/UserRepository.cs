using System.ComponentModel.DataAnnotations;
using Domain.Entities;
using Domain.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Infra.Data.Repositories;

public sealed class UserRepository(UserManager<User> users) : IUserRepository
{
    public Task<User?> Find(Guid id, CancellationToken ct) =>
        users.Users.SingleOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<User>> List(int offset, int limit, CancellationToken ct) =>
        await users.Users.AsNoTracking().OrderBy(x => x.Id).Skip(offset).Take(limit).ToListAsync(ct);

    public Task Create(User user, string password) => Persist(users.CreateAsync(user, password));
    public Task Update(User user) => Persist(users.UpdateAsync(user));
    public Task Delete(User user) => Persist(users.DeleteAsync(user));

    private static async Task Persist(Task<IdentityResult> operation)
    {
        try
        {
            var result = await operation;
            if (result.Succeeded) return;
            if (result.Errors.Any(e => e.Code is "DuplicateEmail" or "DuplicateUserName" or "ConcurrencyFailure"))
                throw new ConflictException("Conta duplicada ou alterada por outra operação.");
            throw new ValidationException(string.Join(" ", result.Errors.Select(e => e.Description)));
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.ForeignKeyViolation or PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflictException("Conta duplicada ou com registros vinculados.");
        }
    }
}
