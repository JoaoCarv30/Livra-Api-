using Domain.Entities;
using Domain.Repositories;

namespace Domain.Services;

public sealed record ReadingDay(DateOnly Date, TimeSpan ReadingTime);

public sealed class ReadingActivityService(IRepository<ReadingSession> readingSessions)
{
    public async Task<IReadOnlyList<ReadingDay>> GetActivity(Guid userId, DateOnly firstDay, int dayCount,
        DateTimeOffset now, TimeZoneInfo timeZone, CancellationToken cancellationToken)
    {
        var startOfDay = GetStartOfDay(firstDay, timeZone);
        var currentTime = now.UtcDateTime;
        var sessions = await readingSessions.List(session =>
            session.UserBook.UserId == userId && session.StartedAt < currentTime &&
            session.FinishedAt > startOfDay && session.FinishedAt <= currentTime,
            0, int.MaxValue, cancellationToken);

        var orderedSessions = sessions.OrderBy(session => session.StartedAt).ToArray();
        var days = new List<ReadingDay>(dayCount);
        for (var index = 0; index < dayCount; index++)
        {
            var date = firstDay.AddDays(index);
            var nextDay = GetStartOfDay(date.AddDays(1), timeZone);
            days.Add(new ReadingDay(date, CalculateReadingTime(orderedSessions, startOfDay, nextDay)));
            startOfDay = nextDay;
        }

        return days;
    }

    private static TimeSpan CalculateReadingTime(IEnumerable<ReadingSession> sessions, DateTime startOfDay, DateTime nextDay)
    {
        var countedUntil = startOfDay;
        var readingTime = TimeSpan.Zero;
        foreach (var session in sessions)
        {
            if (session.StartedAt >= nextDay)
            {
                break;
            }

            // Limita a sessão ao dia local e evita contar intervalos sobrepostos duas vezes.
            var start = session.StartedAt > countedUntil ? session.StartedAt : countedUntil;
            var end = session.FinishedAt!.Value < nextDay ? session.FinishedAt.Value : nextDay;
            if (end > start)
            {
                readingTime += end - start;
                countedUntil = end;
            }
        }

        return readingTime;
    }

    private static DateTime GetStartOfDay(DateOnly date, TimeZoneInfo timeZone)
    {
        var localMidnight = date.ToDateTime(TimeOnly.MinValue);
        while (timeZone.IsInvalidTime(localMidnight))
        {
            localMidnight = localMidnight.AddMinutes(1);
        }

        if (timeZone.IsAmbiguousTime(localMidnight))
        {
            var earliestOffset = timeZone.GetAmbiguousTimeOffsets(localMidnight).Max();
            return new DateTimeOffset(localMidnight, earliestOffset).UtcDateTime;
        }

        return TimeZoneInfo.ConvertTimeToUtc(localMidnight, timeZone);
    }
}
