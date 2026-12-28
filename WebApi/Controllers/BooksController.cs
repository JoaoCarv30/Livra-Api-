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

    [HttpGet("discover")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<IReadOnlyList<DiscoverBookDto>>> Discover(
        CancellationToken cancellationToken, [FromQuery] string? title = null,
        [FromQuery, Range(0, int.MaxValue)] int offset = 0, [FromQuery, Range(1, 100)] int limit = 25) =>
        Ok(await bookAppService.Discover(Actor, title, offset, limit, cancellationToken));

    [HttpGet("{id:guid}/details")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<BookDetailsDto>> GetDetails(Guid id, CancellationToken cancellationToken) =>
        Ok(await bookAppService.GetDetails(Actor, id, cancellationToken));

    [HttpGet("GetByName")]
    [ResponseCache(NoStore = true)]
    public async Task<ActionResult<BookDto>> GetByName([FromQuery, Required] string name,
        CancellationToken cancellationToken, [FromQuery] string? isbn = null)
    {
        try
        {
            var book = await bookAppService.GetByName(Actor, name, cancellationToken, isbn);
            return Ok(book);
        }
        catch (GoogleBooksPersistenceDisabledException)
        {
            return Problem(statusCode: 422, title: "Livro encontrado apenas no Google Books. A gravação dessa fonte está desativada.");
        }
        catch (RateLimitException exception)
        {
            if (exception.RetryAfter != null)
            {
                Response.Headers.RetryAfter = exception.RetryAfter.ToString();
            }
            return Problem(statusCode: 429, title: "Limite de consultas do provedor de livros atingido.");
        }
        catch (TimeoutException)
        {
            return Problem(statusCode: 504, title: "Tempo de resposta do provedor de livros excedido.");
        }
        catch (Exception exception) when (exception is HttpRequestException or InvalidDataException)
        {
            return Problem(statusCode: 502, title: "Falha ao consultar o provedor de livros.");
        }
    }
}
