using Application.Crud;
using Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers.Base;

public abstract class CatalogController<T, TInput, TOutput>(CrudAppService<T, TInput, TOutput> app)
    : CrudController<T, TInput, TOutput>(app) where T : class, IEntity, new()
{
    [Authorize(Roles = "Admin")]
    public override Task<IActionResult> Create([FromBody] TInput input, CancellationToken ct) => base.Create(input, ct);

    [Authorize(Roles = "Admin")]
    public override Task<IActionResult> Update(Guid id, [FromBody] TInput input, CancellationToken ct) =>
        base.Update(id, input, ct);

    [Authorize(Roles = "Admin")]
    public override Task<IActionResult> Delete(Guid id, CancellationToken ct) => base.Delete(id, ct);
}
