using Application.Crud;
using Domain.Entities;
using WebApi.Controllers.Base;

namespace WebApi.Controllers;

public sealed class BooksController(BookAppService app)
    : CatalogController<Book, BookInput, BookDto>(app)
{
}
