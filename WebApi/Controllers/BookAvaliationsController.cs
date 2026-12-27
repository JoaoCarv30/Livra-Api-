using Application.Crud;
using Domain.Entities;
using WebApi.Controllers.Base;

namespace WebApi.Controllers;

public sealed class BookAvaliationsController(BookAvaliationAppService app)
    : CrudController<BookAvaliation, BookAvaliationInput, BookAvaliationDto>(app)
{
}
