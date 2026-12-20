using Application.Crud;
using Domain.Entities;
using WebApi.Controllers.Base;

namespace WebApi.Controllers;

public sealed class UserBooksController(UserBookAppService app)
    : CrudController<UserBook, UserBookInput, UserBookDto>(app)
{
}
