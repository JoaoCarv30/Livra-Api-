using Application.Crud;
using Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using WebApi.Controllers.Base;

namespace WebApi.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class BookAvaliationsController(BookAvaliationAppService app)
    : CrudController<BookAvaliation, BookAvaliationInput, BookAvaliationDto>(app)
{
}
