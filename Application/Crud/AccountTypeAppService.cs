using System.ComponentModel.DataAnnotations;
using Domain.Entities;
using Domain.Services;

namespace Application.Crud;

public sealed record AccountTypeInput(
    [Required] string Name);

public sealed record AccountTypeDto(
    Guid Id,
    string Name);

public sealed class AccountTypeAppService(AccountTypeService service)
    : CrudAppService<AccountType, AccountTypeInput, AccountTypeDto>(service)
{
    protected override AccountTypeDto ToDto(AccountType item) => new(
        item.Id, item.Name);

    protected override void Apply(AccountTypeInput input, AccountType item, bool creating)
    {
        item.Name = input.Name.Trim();
    }
}
