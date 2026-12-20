using Domain.Entities;

namespace Domain.Repositories;

public interface IUserRepository
{
    Task<User?> Find(Guid id, CancellationToken ct);
    Task<IReadOnlyList<User>> List(int offset, int limit, CancellationToken ct);
    Task Create(User user, string password);
    Task Update(User user);
    Task Delete(User user);
}
