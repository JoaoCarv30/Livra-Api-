using Application.Crud;
using Domain.Entities;
using WebApi.Controllers.Base;

namespace WebApi.Controllers;

public sealed class AccountTypesController(AccountTypeAppService app)
    : CatalogController<AccountType, AccountTypeInput, AccountTypeDto>(app)
{
}
