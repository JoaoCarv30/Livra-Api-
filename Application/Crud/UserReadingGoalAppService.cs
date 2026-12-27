using Domain.Entities;
using Domain.Services;

namespace Application.Crud;

public sealed record UserReadingGoalInput(int DailyReadingMinutes = UserReadingGoal.DefaultDailyMinutes);

public record UserReadingGoalDto(Guid Id, Guid UserId, int DailyReadingMinutes, DateTime CreatedAt, DateTime UpdatedAt);

public sealed record UserReadingGoalProgressDto(Guid Id, Guid UserId, int DailyReadingMinutes,
    DateTime CreatedAt, DateTime UpdatedAt, int CompletedMinutes)
    : UserReadingGoalDto(Id, UserId, DailyReadingMinutes, CreatedAt, UpdatedAt)
{
    private DailyGoalDto Progress => new(DailyReadingMinutes, CompletedMinutes);
    public int RemainingMinutes => Progress.RemainingMinutes;
    public int ProgressPercentage => Progress.ProgressPercentage;
    public bool Completed => Progress.Completed;
}

public readonly record struct DailyGoalDto(int TargetMinutes, int CompletedMinutes)
{
    public int RemainingMinutes => Math.Max(0, TargetMinutes - CompletedMinutes);
    public int ProgressPercentage => Math.Min(100, CompletedMinutes * 100 / TargetMinutes);
    public bool Completed => CompletedMinutes >= TargetMinutes;
}

public sealed class UserReadingGoalAppService
    : CrudAppService<UserReadingGoal, UserReadingGoalInput, UserReadingGoalDto>
{
    private readonly UserReadingGoalService userReadingGoalService;

    public UserReadingGoalAppService(UserReadingGoalService userReadingGoalService) : base(userReadingGoalService)
    {
        this.userReadingGoalService = userReadingGoalService;
    }

    public async Task<UserReadingGoalProgressDto> GetByUserId(Guid actor, Guid userId,
        TimeZoneInfo timeZone, CancellationToken cancellationToken)
    {
        var (goal, completedMinutes) = await userReadingGoalService.GetByUserId(actor, userId, timeZone, cancellationToken);
        return new UserReadingGoalProgressDto(goal.Id, goal.UserId, goal.DailyReadingMinutes,
            goal.CreatedAt, goal.UpdatedAt, completedMinutes);
    }

    protected override UserReadingGoalDto ToDto(UserReadingGoal goal)
    {
        return new UserReadingGoalDto(goal.Id, goal.UserId, goal.DailyReadingMinutes, goal.CreatedAt, goal.UpdatedAt);
    }

    protected override void Apply(UserReadingGoalInput input, UserReadingGoal goal, bool creating)
    {
        goal.DailyReadingMinutes = input.DailyReadingMinutes;
    }
}
