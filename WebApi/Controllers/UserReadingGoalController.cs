using Application.Crud;
using Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using WebApi.Controllers.Base;

namespace WebApi.Controllers;

public sealed class UserReadingGoalController : CrudController<UserReadingGoal, UserReadingGoalInput, UserReadingGoalDto>
{
    private readonly UserReadingGoalAppService userReadingGoalAppService;

    public UserReadingGoalController(UserReadingGoalAppService userReadingGoalAppService) : base(userReadingGoalAppService)
    {
        this.userReadingGoalAppService = userReadingGoalAppService;
    }

    [HttpGet("GetByUserId")]
    public async Task<ActionResult<UserReadingGoalProgressDto>> GetByUserId(
        [FromQuery, BindRequired] Guid userId, CancellationToken cancellationToken,
        [FromQuery] string timeZoneId = "America/Sao_Paulo")
    {
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var timeZone))
        {
            return BadRequest("Fuso horário inválido.");
        }

        var progress = await userReadingGoalAppService.GetByUserId(Actor, userId, timeZone, cancellationToken);
        return Ok(progress);
    }
}
