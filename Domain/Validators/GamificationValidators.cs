using System.ComponentModel.DataAnnotations;
using Domain.Entities;
using Domain.Repositories;

namespace Domain.Validators;

public sealed class AchievementValidator : IValidator<Achievement>
{
    public Task Validate(Achievement achievement, Guid actor, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(achievement.Name))
        {
            throw new ValidationException("Informe o nome da conquista.");
        }

        if (!Enum.IsDefined(achievement.SkillLevel))
        {
            throw new ValidationException("Nível de conquista inválido.");
        }

        return Task.CompletedTask;
    }
}

public sealed class UserStreakValidator(IRepository<UserStreak> streaks, IUserRepository users)
    : IValidator<UserStreak>
{
    public async Task Validate(UserStreak streak, Guid actor, CancellationToken cancellationToken)
    {
        if (streak.CurrentStreak < 0 || streak.LongestStreak < streak.CurrentStreak || streak.AvailableFreezes < 0)
        {
            throw new ValidationException("Os contadores não podem ser negativos e o recorde deve ser pelo menos igual à ofensiva atual.");
        }

        if (streak.StreakStartedAt > streak.LastReadingDate)
        {
            throw new ValidationException("O início da ofensiva não pode ser posterior à última leitura.");
        }

        if (await users.Find(streak.UserId, cancellationToken) == null)
        {
            throw new ValidationException("Usuário inexistente.");
        }

        if (await streaks.Exists(existing => existing.UserId == streak.UserId && existing.Id != streak.Id, cancellationToken))
        {
            throw new ConflictException("O usuário já possui uma ofensiva.");
        }
    }
}

public sealed class UserAchievementValidator(IRepository<UserAchievement> userAchievements,
    IRepository<Achievement> achievements, IUserRepository users) : IValidator<UserAchievement>
{
    public async Task Validate(UserAchievement userAchievement, Guid actor, CancellationToken cancellationToken)
    {
        if (await users.Find(userAchievement.UserId, cancellationToken) == null)
        {
            throw new ValidationException("Usuário inexistente.");
        }

        if (!await achievements.Exists(achievement => achievement.Id == userAchievement.AchievementId, cancellationToken))
        {
            throw new ValidationException("Conquista inexistente.");
        }

        var alreadyUnlocked = await userAchievements.Exists(existing =>
            existing.UserId == userAchievement.UserId &&
            existing.AchievementId == userAchievement.AchievementId &&
            existing.Id != userAchievement.Id, cancellationToken);

        if (alreadyUnlocked)
        {
            throw new ConflictException("O usuário já desbloqueou esta conquista.");
        }
    }
}
