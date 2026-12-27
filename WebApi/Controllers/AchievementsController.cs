using Application.Crud;
using Domain.Entities;
using WebApi.Controllers.Base;

namespace WebApi.Controllers;

public sealed class AchievementsController(AchievementAppService achievementAppService)
    : CatalogController<Achievement, AchievementInput, AchievementDto>(achievementAppService)
{
}
