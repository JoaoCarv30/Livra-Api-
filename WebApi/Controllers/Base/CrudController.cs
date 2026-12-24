using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Application.Crud;
using Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers.Base;

[ApiController, Authorize, Route("api/[controller]")]
public abstract class CrudController<T, TInput, TOutput>(CrudAppService<T, TInput, TOutput> app)
    : ControllerBase where T : class, IEntity, new()
{
    protected Guid Actor => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct, [Range(0, int.MaxValue)] int offset = 0,
        [Range(1, 100)] int limit = 25) => Ok(await app.List(Actor, offset, limit, ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct) => Ok(await app.Get(Actor, id, ct));

    [HttpPost]
    public virtual async Task<IActionResult> Create([FromBody] TInput input, CancellationToken ct)
    {
        var result = await app.Create(Actor, input, ct);
        return CreatedAtAction(nameof(Get), new { id = result.Id }, result.Body);
    }

    [HttpPut("{id:guid}")]
    public virtual async Task<IActionResult> Update(Guid id, [FromBody] TInput input, CancellationToken ct)
    {
        await app.Update(Actor, id, input, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public virtual async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await app.Delete(Actor, id, ct);
        return NoContent();
    }
}
