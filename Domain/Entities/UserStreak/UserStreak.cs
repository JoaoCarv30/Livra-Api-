namespace Domain.Entities;

public sealed class UserStreak : Entity
{
    public Guid UserId { get; set; }
    public int CurrentStreak { get; set; }
    public int LongestStreak { get; set; }
    public DateOnly? LastReadingDate { get; set; }
    public DateOnly? StreakStartedAt { get; set; }
    public int AvailableFreezes { get; set; }

    public User User { get; set; } = null!;
}
