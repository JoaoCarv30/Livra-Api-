using System.Security.Claims;
using Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController, Authorize, Route("api/[controller]")]
[ResponseCache(NoStore = true)]
public sealed class ReadersController(ReaderProfileAppService app) : ControllerBase
{
    [HttpGet("{id:guid}/profile")]
    public async Task<ActionResult<ReaderProfileDto>> Profile(Guid id, CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actor))
            return Unauthorized();

        return Ok(await app.Get(actor, id, ct));
    }
}
