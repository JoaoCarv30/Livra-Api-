using System.ComponentModel.DataAnnotations;
using Application.Services;
using Domain.Entities;
using Domain.Services;

namespace Application.Crud;

public sealed record CreateUserInput([Required, EmailAddress, MaxLength(256)] string Email,
    [Required, MaxLength(256)] string Password, [MaxLength(256)] string? Name,
    [MaxLength(256)] string? LastName, Guid? AccountTypeId);

public sealed record UpdateUserInput([MaxLength(256)] string? Name, [MaxLength(256)] string? LastName,
    Guid AccountTypeId);

public sealed record UserDto(Guid Id, string? Email, string? Name, string? LastName,
    Guid AccountTypeId, DateTime DateRegister);

public sealed class UserAppService(UserService service, AuthenticationAppService auth)
{
    private static UserDto ToDto(User user) =>
        new(user.Id, user.Email, user.Name, user.LastName, user.AccountTypeId, user.DateRegister);

    public async Task<IEnumerable<UserDto>> List(int offset, int limit, CancellationToken ct) =>
        (await service.List(offset, limit, ct)).Select(ToDto);

    public async Task<UserDto> Get(Guid id, CancellationToken ct) => ToDto(await service.Get(id, ct));

    public async Task<UserDto> Create(CreateUserInput input, CancellationToken ct)
    {
        var user = new User
        {
            Id = Guid.NewGuid(), Email = input.Email, UserName = input.Email,
            Name = input.Name?.Trim(), LastName = input.LastName?.Trim(),
            AccountTypeId = input.AccountTypeId ?? AccountType.FreeId
        };
        await service.Create(user, input.Password, ct);
        await auth.SendCode(input.Email, confirmation: true);
        return ToDto(user);
    }

    public Task Update(Guid id, UpdateUserInput input, CancellationToken ct) =>
        service.Update(id, input.Name?.Trim(), input.LastName?.Trim(), input.AccountTypeId, ct);

    public Task Delete(Guid actor, Guid id, CancellationToken ct) => service.Delete(actor, id, ct);
}
