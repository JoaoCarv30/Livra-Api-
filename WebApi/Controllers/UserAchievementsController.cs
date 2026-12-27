using Application.Crud;
using Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using WebApi.Controllers.Base;

namespace WebApi.Controllers;

public sealed class UserAchievementsController : CatalogController<UserAchievement, UserAchievementInput, UserAchievementDto>
{
    private readonly UserAchievementAppService userAchievementAppService;

    public UserAchievementsController(UserAchievementAppService userAchievementAppService) : base(userAchievementAppService)
    {
        this.userAchievementAppService = userAchievementAppService;
    }

    [HttpGet("GetByUserId")]
    public async Task<ActionResult<IReadOnlyList<UserAchievementDto>>> GetByUserId(
        [FromQuery, BindRequired] Guid userId, CancellationToken cancellationToken)
    {
        var userAchievements = await userAchievementAppService.GetByUserId(Actor, userId, cancellationToken);
        return Ok(userAchievements);
    }
}
