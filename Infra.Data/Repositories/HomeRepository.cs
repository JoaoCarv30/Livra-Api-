using Domain.Entities;
using Domain.Enums;
using Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Infra.Data.Repositories;

public sealed class HomeRepository(BaseContext database) : IHomeRepository
{
    public Task<HomeProfile?> GetProfile(Guid userId, CancellationToken cancellationToken)
    {
        return database.Users
            .Where(user => user.Id == userId)
            .Select(user => new HomeProfile(
                user.Name,
                user.UserStreak == null ? 0 : user.UserStreak.CurrentStreak,
                user.UserStreak == null ? 0 : user.UserStreak.LongestStreak,
                user.UserStreak == null ? 0 : user.UserStreak.AvailableFreezes,
                user.UserReadingGoal == null ? UserReadingGoal.DefaultDailyMinutes : user.UserReadingGoal.DailyReadingMinutes))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public Task<CurrentReading?> GetCurrentReading(Guid userId, DateTime currentTime, CancellationToken cancellationToken)
    {
        return database.UserBooks
            .Where(entry => entry.UserId == userId && entry.ReadingStatus == ReadingStatus.Reading)
            .OrderByDescending(entry => entry.ReadingSessions
                .Where(session => session.StartedAt <= currentTime)
                .Max(session => (DateTime?)session.StartedAt) ?? DateTime.MinValue)
            .ThenByDescending(entry => entry.UpdatedAt)
            .ThenBy(entry => entry.Id)
            .Select(entry => new CurrentReading(
                entry.Id, entry.BookId, entry.Book.Title, entry.Book.Author.Name,
                entry.Book.CoverImageSourceUrl, entry.Book.CoverImageObjectKey,
                entry.CurrentPage, entry.Book.PageCount))
            .FirstOrDefaultAsync(cancellationToken);
    }
}
