using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController, Authorize, Route("api/[controller]")]
[ResponseCache(NoStore = true)]
public sealed class CommunityController(CommunityAppService app) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<CommunityPostDto>>> Get(CancellationToken ct,
        [Range(0, int.MaxValue)] int offset = 0, [Range(1, 100)] int limit = 25)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actor))
            return Unauthorized();

        return Ok(await app.Feed(actor, offset, limit, ct));
    }

    [HttpGet("posts/{postId:guid}/comments")]
    public Task<List<Domain.Repositories.CommunityComment>> Comments(Guid postId, CancellationToken ct,
        [Range(0, int.MaxValue)] int offset = 0, [Range(1, 100)] int limit = 25)
        => app.Comments(postId, offset, limit, ct);
}
