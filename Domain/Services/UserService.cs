using Domain.Entities;
using Domain.Repositories;
using Domain.Validators;

namespace Domain.Services;

public sealed class UserService(IUserRepository repository, UserProfileValidator validator)
{
    public Task<IReadOnlyList<User>> List(int offset, int limit, CancellationToken ct) =>
        repository.List(offset, limit, ct);

    public async Task<User> Get(Guid id, CancellationToken ct) =>
        await repository.Find(id, ct) ?? throw new ResourceNotFoundException();

    public async Task Create(User user, string password, CancellationToken ct)
    {
        await validator.Validate(user, ct);
        await repository.Create(user, password);
    }

    public async Task Update(Guid id, string? name, string? lastName, Guid typeId, CancellationToken ct)
    {
        var user = await Get(id, ct);
        user.Name = name;
        user.LastName = lastName;
        user.AccountTypeId = typeId;
        await validator.Validate(user, ct);
        await repository.Update(user);
    }

    public async Task Delete(Guid actor, Guid id, CancellationToken ct)
    {
        if (actor == id) throw new ConflictException("Não é possível excluir a própria conta administrativa.");
        await repository.Delete(await Get(id, ct));
    }
}
