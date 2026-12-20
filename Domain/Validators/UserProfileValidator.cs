using System.ComponentModel.DataAnnotations;
using Domain.Entities;
using Domain.Repositories;

namespace Domain.Validators;

public sealed class UserProfileValidator(IRepository<AccountType> types)
{
    public async Task Validate(User user, CancellationToken ct)
    {
        if (!await types.Exists(x => x.Id == user.AccountTypeId, ct))
            throw new ValidationException("Tipo de conta inexistente.");
    }
}
