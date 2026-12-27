using Domain.Repositories;

namespace Domain.Services;

public sealed record HomeOverview(HomeProfile Profile, CurrentReading? CurrentReading,
    IReadOnlyList<ReadingDay> WeeklyActivity, DateOnly Today);

public sealed class HomeService(IHomeRepository homeRepository, ReadingActivityService readingActivityService,
    TimeProvider clock)
{
    public async Task<HomeOverview> Get(Guid userId, TimeZoneInfo timeZone, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, timeZone).Date);
        var daysSinceMonday = ((int)today.DayOfWeek + 6) % 7;
        var monday = today.AddDays(-daysSinceMonday);

        var profile = await homeRepository.GetProfile(userId, cancellationToken)
            ?? throw new ResourceNotFoundException();
        var currentReading = await homeRepository.GetCurrentReading(userId, now.UtcDateTime, cancellationToken);
        var weeklyActivity = await readingActivityService.GetActivity(userId, monday, 7, now, timeZone, cancellationToken);
        return new HomeOverview(profile, currentReading, weeklyActivity, today);
    }
}
