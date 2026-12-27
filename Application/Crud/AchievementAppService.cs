using System.ComponentModel.DataAnnotations;
using Domain.Entities;
using Domain.Enums;
using Domain.Services;

namespace Application.Crud;

public sealed record AchievementInput([Required] string Name, string? Description, SkillLevel SkillLevel);

public sealed record AchievementDto(Guid Id, string Name, string? Description, SkillLevel SkillLevel,
    DateTime CreatedAt, DateTime UpdatedAt);

public sealed class AchievementAppService(AchievementService achievementService)
    : CrudAppService<Achievement, AchievementInput, AchievementDto>(achievementService)
{
    protected override AchievementDto ToDto(Achievement achievement)
    {
        return new AchievementDto(achievement.Id, achievement.Name, achievement.Description,
            achievement.SkillLevel, achievement.CreatedAt, achievement.UpdatedAt);
    }

    protected override void Apply(AchievementInput input, Achievement achievement, bool creating)
    {
        achievement.Name = input.Name.Trim();
        achievement.Description = input.Description?.Trim();
        achievement.SkillLevel = input.SkillLevel;
    }
}
