using System.ComponentModel.DataAnnotations;
using Domain.Entities;
using Domain.Services;

namespace Application.Crud;

public sealed record UserStreakInput(Guid UserId, int CurrentStreak, int LongestStreak,
    DateOnly? LastReadingDate, DateOnly? StreakStartedAt, int AvailableFreezes);

public sealed record UserStreakDto(Guid Id, Guid UserId, int CurrentStreak, int LongestStreak,
    DateOnly? LastReadingDate, DateOnly? StreakStartedAt, int AvailableFreezes,
    DateTime CreatedAt, DateTime UpdatedAt);

public sealed class UserStreakAppService : CrudAppService<UserStreak, UserStreakInput, UserStreakDto>
{
    private readonly UserStreakService userStreakService;

    public UserStreakAppService(UserStreakService userStreakService) : base(userStreakService)
    {
        this.userStreakService = userStreakService;
    }

    public async Task<UserStreakDto> GetByUserId(Guid actor, Guid userId, CancellationToken cancellationToken)
    {
        var streak = await userStreakService.GetByUserId(actor, userId, cancellationToken);
        return ToDto(streak);
    }

    protected override UserStreakDto ToDto(UserStreak streak)
    {
        return new UserStreakDto(streak.Id, streak.UserId, streak.CurrentStreak, streak.LongestStreak,
            streak.LastReadingDate, streak.StreakStartedAt, streak.AvailableFreezes, streak.CreatedAt, streak.UpdatedAt);
    }

    protected override void Apply(UserStreakInput input, UserStreak streak, bool creating)
    {
        if (!creating && streak.UserId != input.UserId)
        {
            throw new ValidationException("Não é possível transferir uma ofensiva para outro usuário.");
        }

        streak.UserId = input.UserId;
        streak.CurrentStreak = input.CurrentStreak;
        streak.LongestStreak = input.LongestStreak;
        streak.LastReadingDate = input.LastReadingDate;
        streak.StreakStartedAt = input.StreakStartedAt;
        streak.AvailableFreezes = input.AvailableFreezes;
    }
}
