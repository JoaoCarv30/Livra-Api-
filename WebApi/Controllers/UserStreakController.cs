using Application.Crud;
using Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using WebApi.Controllers.Base;

namespace WebApi.Controllers;

public sealed class UserStreakController : CatalogController<UserStreak, UserStreakInput, UserStreakDto>
{
    private readonly UserStreakAppService userStreakAppService;

    public UserStreakController(UserStreakAppService userStreakAppService) : base(userStreakAppService)
    {
        this.userStreakAppService = userStreakAppService;
    }

    [HttpGet("GetByUserId")]
    public async Task<ActionResult<UserStreakDto>> GetByUserId(
        [FromQuery, BindRequired] Guid userId, CancellationToken cancellationToken)
    {
        var userStreak = await userStreakAppService.GetByUserId(Actor, userId, cancellationToken);
        return Ok(userStreak);
    }
}
