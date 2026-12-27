using Domain.Enums;

namespace Domain.Entities;

public sealed class Achievement : Entity
{
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public SkillLevel SkillLevel { get; set; } = SkillLevel.Bronze;

    public ICollection<UserAchievement> UserAchievements { get; set; } = [];
}
