using System.ComponentModel.DataAnnotations;
using Application.Crud;
using Domain.Entities;
using Integration.BookExtractor;
using Microsoft.AspNetCore.Mvc;
using WebApi.Controllers.Base;

namespace WebApi.Controllers;

public sealed class BooksController
    : CatalogController<Book, BookInput, BookDto>
{
    private readonly BookAppService bookAppService;

    public BooksController(BookAppService bookAppService) : base(bookAppService)
    {
        this.bookAppService = bookAppService;
    }

    [HttpGet("GetByName")]
    [ResponseCache(NoStore = true)]
    public async Task<ActionResult<BookDto>> GetByName([FromQuery, Required] string name, CancellationToken cancellationToken)
    {
        try
        {
            var book = await bookAppService.GetByName(Actor, name, cancellationToken);
            return Ok(book);
        }
        catch (RateLimitException exception)
        {
            if (exception.RetryAfter != null)
            {
                Response.Headers.RetryAfter = exception.RetryAfter.ToString();
            }
            return Problem(statusCode: 429, title: "Limite de consultas da Open Library atingido.");
        }
        catch (TimeoutException)
        {
            return Problem(statusCode: 504, title: "Tempo de resposta da Open Library excedido.");
        }
        catch (Exception exception) when (exception is HttpRequestException or InvalidDataException)
        {
            return Problem(statusCode: 502, title: "Falha ao consultar a Open Library.");
        }
    }
}
