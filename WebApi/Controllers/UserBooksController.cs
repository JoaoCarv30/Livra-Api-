using Application.Crud;
using Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using WebApi.Controllers.Base;

namespace WebApi.Controllers;

public sealed class UserBooksController : CrudController<UserBook, UserBookInput, UserBookDto>
{
    private readonly UserBookAppService userBookAppService;

    public UserBooksController(UserBookAppService userBookAppService) : base(userBookAppService)
    {
        this.userBookAppService = userBookAppService;
    }

    [HttpGet("Filter")]
    public async Task<ActionResult<IReadOnlyList<UserBookLibraryDto>>> Filter(
        [FromQuery] UserBookFilterDto filter, CancellationToken cancellationToken)
    {
        var userBooks = await userBookAppService.Filter(Actor, filter, cancellationToken);
        return Ok(userBooks);
    }

    [HttpGet("GetByUserId")]
    public async Task<ActionResult<IReadOnlyList<UserBookDto>>> GetByUserId(
        [FromQuery, BindRequired] Guid userId, CancellationToken cancellationToken)
    {
        var userBooks = await userBookAppService.GetByUserId(Actor, userId, cancellationToken);
        return Ok(userBooks);
    }
}
