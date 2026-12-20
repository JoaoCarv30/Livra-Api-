using Application.Crud;
using Domain.Entities;
using WebApi.Controllers.Base;

namespace WebApi.Controllers;

public sealed class AuthorsController(AuthorAppService app)
    : CatalogController<Author, AuthorInput, AuthorDto>(app)
{
}
