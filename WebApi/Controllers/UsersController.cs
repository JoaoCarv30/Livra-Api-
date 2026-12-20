using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Application.Crud;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController, Authorize(Roles = "Admin"), Route("api/[controller]")]
public sealed class UsersController(UserAppService app) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct, [Range(0, int.MaxValue)] int offset = 0,
        [Range(1, 100)] int limit = 25) => Ok(await app.List(offset, limit, ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct) => Ok(await app.Get(id, ct));

    [HttpPost]
    public async Task<IActionResult> Create(CreateUserInput input, CancellationToken ct)
    {
        var user = await app.Create(input, ct);
        return CreatedAtAction(nameof(Get), new { id = user.Id }, user);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateUserInput input, CancellationToken ct)
    {
        await app.Update(id, input, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await app.Delete(Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!), id, ct);
        return NoContent();
    }
}
