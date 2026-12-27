using Application.Crud;
using Domain.Repositories;
using Domain.Services;

namespace Application.Services;

public sealed record HomeDto(string? UserName, HomeStreakDto Streak, IReadOnlyList<WeeklyActivityDto> WeeklyActivity,
    CurrentReading? CurrentReading, DailyGoalDto DailyGoal);

public sealed record HomeStreakDto(int CurrentStreak, int LongestStreak, int AvailableFreezes);

public sealed record WeeklyActivityDto(DateOnly Date, string Day, bool IsToday, bool Completed, int CompletedMinutes);

public sealed class HomeAppService(HomeService homeService)
{
    public async Task<HomeDto> Get(Guid userId, TimeZoneInfo timeZone, CancellationToken cancellationToken)
    {
        var overview = await homeService.Get(userId, timeZone, cancellationToken);
        var profile = overview.Profile;
        var streak = new HomeStreakDto(profile.CurrentStreak, profile.LongestStreak, profile.AvailableFreezes);
        var weeklyActivity = overview.WeeklyActivity.Select(activity => new WeeklyActivityDto(
            activity.Date, activity.Date.DayOfWeek.ToString(), activity.Date == overview.Today,
            activity.ReadingTime > TimeSpan.Zero, (int)activity.ReadingTime.TotalMinutes)).ToList();
        var today = weeklyActivity.Single(activity => activity.IsToday);
        var dailyGoal = new DailyGoalDto(profile.DailyReadingMinutes, today.CompletedMinutes);

        return new HomeDto(profile.Name, streak, weeklyActivity, overview.CurrentReading, dailyGoal);
    }
}
