using System.Security.Claims;
using Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
[ResponseCache(NoStore = true)]
public sealed class HomeController(HomeAppService homeAppService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<HomeDto>> Get(CancellationToken cancellationToken,
        [FromQuery] string timeZoneId = "America/Sao_Paulo")
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            return Unauthorized();
        }

        if (!TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var timeZone))
        {
            return BadRequest("Fuso horário inválido.");
        }

        var home = await homeAppService.Get(userId, timeZone, cancellationToken);
        return Ok(home);
    }
}
