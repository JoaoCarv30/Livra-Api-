namespace Domain.Entities;

public sealed class UserReadingGoal : Entity
{
    public const int DefaultDailyMinutes = 30;
    public const int MaximumDailyMinutes = 24 * 60;

    public Guid UserId { get; set; }
    public int DailyReadingMinutes { get; set; } = DefaultDailyMinutes;

    public User User { get; set; } = null!;
}
