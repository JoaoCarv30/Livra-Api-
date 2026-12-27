using System.ComponentModel.DataAnnotations;
using Domain.Entities;
using Domain.Services;

namespace Application.Crud;

public sealed record UserAchievementInput(Guid UserId, Guid AchievementId, DateTimeOffset? UnlockedAt);

public sealed record UserAchievementDto(Guid Id, Guid UserId, Guid AchievementId, DateTime UnlockedAt,
    DateTime CreatedAt, DateTime UpdatedAt);

public sealed class UserAchievementAppService
    : CrudAppService<UserAchievement, UserAchievementInput, UserAchievementDto>
{
    private readonly UserAchievementService userAchievementService;

    public UserAchievementAppService(UserAchievementService userAchievementService) : base(userAchievementService)
    {
        this.userAchievementService = userAchievementService;
    }

    public async Task<IReadOnlyList<UserAchievementDto>> GetByUserId(Guid actor, Guid userId,
        CancellationToken cancellationToken)
    {
        var achievements = await userAchievementService.GetByUserId(actor, userId, cancellationToken);
        return achievements.Select(ToDto).ToList();
    }

    protected override UserAchievementDto ToDto(UserAchievement userAchievement)
    {
        return new UserAchievementDto(userAchievement.Id, userAchievement.UserId, userAchievement.AchievementId,
            userAchievement.UnlockedAt, userAchievement.CreatedAt, userAchievement.UpdatedAt);
    }

    protected override void Apply(UserAchievementInput input, UserAchievement userAchievement, bool creating)
    {
        if (!creating && (input.UserId != userAchievement.UserId || input.AchievementId != userAchievement.AchievementId))
        {
            throw new ValidationException("Não é possível alterar o usuário ou a conquista do vínculo.");
        }

        userAchievement.UserId = input.UserId;
        userAchievement.AchievementId = input.AchievementId;
        if (input.UnlockedAt.HasValue)
        {
            userAchievement.UnlockedAt = input.UnlockedAt.Value.UtcDateTime;
        }
    }
}
