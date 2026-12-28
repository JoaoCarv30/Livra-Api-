using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Application.Services;
using Domain.Repositories;
using Domain.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController, Authorize, Route("api/[controller]")]
[ResponseCache(NoStore = true)]
public sealed class FriendshipsController(FriendshipAppService app) : ControllerBase
{
    private Guid Actor => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("~/api/users/search")]
    public Task<List<ReaderSummary>> Search([Required, MaxLength(100)] string term, CancellationToken ct,
        [Range(0, int.MaxValue)] int offset = 0, [Range(1, 100)] int limit = 25)
        => app.Search(Actor, term, offset, limit, ct);

    [HttpGet]
    public Task<List<FriendshipSummary>> Friends(CancellationToken ct,
        [Range(0, int.MaxValue)] int offset = 0, [Range(1, 100)] int limit = 25)
        => app.List(Actor, FriendshipList.Friends, offset, limit, ct);

    [HttpGet("requests/sent")]
    public Task<List<FriendshipSummary>> Sent(CancellationToken ct,
        [Range(0, int.MaxValue)] int offset = 0, [Range(1, 100)] int limit = 25)
        => app.List(Actor, FriendshipList.Sent, offset, limit, ct);

    [HttpGet("requests/received")]
    public Task<List<FriendshipSummary>> Received(CancellationToken ct,
        [Range(0, int.MaxValue)] int offset = 0, [Range(1, 100)] int limit = 25)
        => app.List(Actor, FriendshipList.Received, offset, limit, ct);

    [HttpPost("requests/{receiverId:guid}")]
    public async Task<IActionResult> Send(Guid receiverId, CancellationToken ct)
    {
        var id = await app.Send(Actor, receiverId, ct);
        return CreatedAtAction(nameof(Sent), new { id });
    }

    [HttpPatch("requests/{id:guid}/accept")]
    public async Task<IActionResult> Accept(Guid id, CancellationToken ct)
    {
        await app.Respond(Actor, id, true, ct);
        return NoContent();
    }

    [HttpPatch("requests/{id:guid}/decline")]
    public async Task<IActionResult> Decline(Guid id, CancellationToken ct)
    {
        await app.Respond(Actor, id, false, ct);
        return NoContent();
    }

    [HttpDelete("requests/{id:guid}")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        await app.Cancel(Actor, id, ct);
        return NoContent();
    }

    [HttpDelete("{userId:guid}")]
    public async Task<IActionResult> Remove(Guid userId, CancellationToken ct)
    {
        await app.Remove(Actor, userId, ct);
        return NoContent();
    }

    [HttpGet("discover")]
    public Task<ReaderPage> Discover(CancellationToken ct, [FromQuery, MaxLength(100)] string? term = null,
        [Range(0, int.MaxValue)] int offset = 0, [Range(1, 100)] int limit = 20)
        => app.Discover(Actor, term, offset, limit, ct);
}
