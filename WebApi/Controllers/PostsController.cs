using Application.Crud;
using Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using WebApi.Controllers.Base;

namespace WebApi.Controllers;

public sealed class PostsController : CrudController<Post, PostInput, PostDto>
{
    private readonly PostAppService app;

    public PostsController(PostAppService app) : base(app)
    {
        this.app = app;
    }

    [HttpPut("{postId:guid}/like")]
    public async Task<IActionResult> Like(Guid postId, CancellationToken ct)
    {
        await app.SetLike(Actor, postId, true, ct);
        return NoContent();
    }

    [HttpDelete("{postId:guid}/like")]
    public async Task<IActionResult> Unlike(Guid postId, CancellationToken ct)
    {
        await app.SetLike(Actor, postId, false, ct);
        return NoContent();
    }
}
