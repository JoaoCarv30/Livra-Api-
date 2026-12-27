using System.Net;
using System.Net.Http.Json;
using Application.Services;
using Domain.Entities;
using Domain.Enums;
using Infra.Data;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Tests;

public sealed partial class CrudTests
{
    [Fact]
    public async Task HomeRequiresLoginAndReturnsDefaultsWithoutCreatingRecords()
    {
        using var anonymous = host.CreateClient(new() { BaseAddress = new Uri("https://localhost/api/") });
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("home")).StatusCode);
        using var reader = await Login();
        Assert.Equal(HttpStatusCode.BadRequest, (await reader.GetAsync("home?timeZoneId=invalid")).StatusCode);

        var home = await reader.GetFromJsonAsync<HomeDto>("home");
        Assert.NotNull(home);
        Assert.Null(home.CurrentReading);
        Assert.Equal(0, home.Streak.CurrentStreak);
        Assert.Equal(30, home.DailyGoal.TargetMinutes);
        Assert.Equal(0, home.DailyGoal.CompletedMinutes);
        Assert.Equal(7, home.WeeklyActivity.Count);
        Assert.All(home.WeeklyActivity, day => Assert.False(day.Completed));

        using var scope = host.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<BaseContext>();
        Assert.Empty(database.UserReadingGoals);
        Assert.Empty(database.UserStreaks);
    }

    [Fact]
    public async Task HomeUsesAuthenticatedReaderAndSplitsSessionsAtLocalMidnight()
    {
        var midnight = new DateTime(2026, 12, 25, 3, 0, 0, DateTimeKind.Utc);
        using var homeHost = new TestHost(configureServices: services =>
        {
            services.AddSingleton<TimeProvider>(new FixedClock(midnight.AddHours(10)));
        });
        using var reader = await Login(testHost: homeHost);
        using var scope = homeHost.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<BaseContext>();
        var user = database.Users.Single();
        user.Name = "Marina";
        user.UserStreak = new UserStreak { CurrentStreak = 12, LongestStreak = 25, AvailableFreezes = 2 };
        user.UserReadingGoal = new UserReadingGoal { DailyReadingMinutes = 30 };
        var otherUser = new User { Name = "Outro leitor", Email = "other@example.invalid" };
        database.Users.Add(otherUser);

        UserBook AddBook(User owner, string title, int? pages)
        {
            var entry = new UserBook
            {
                User = owner, ReadingStatus = ReadingStatus.Reading, CurrentPage = 144,
                Book = new Book
                {
                    Title = title, PageCount = pages, Author = new Author { Name = "Matt Haig" },
                    Publisher = new Publisher { Name = "Editora" }, CoverImageSourceUrl = "https://example.org/cover.jpg"
                }
            };
            database.UserBooks.Add(entry);
            return entry;
        }

        var current = AddBook(user, "A Biblioteca da Meia-Noite", 320);
        var older = AddBook(user, "Leitura anterior", null);
        var unrelated = AddBook(otherUser, "Outro livro", 200);
        database.ReadingSessions.AddRange(
            new ReadingSession { UserBook = older, StartedAt = midnight.AddMinutes(-10), FinishedAt = midnight.AddMinutes(8) },
            new ReadingSession { UserBook = current, StartedAt = midnight.AddMinutes(5), FinishedAt = midnight.AddMinutes(18) },
            new ReadingSession { UserBook = unrelated, StartedAt = midnight.AddHours(1), FinishedAt = midnight.AddHours(3) });
        await database.SaveChangesAsync();

        var home = await reader.GetFromJsonAsync<HomeDto>($"home?userId={otherUser.Id}");
        Assert.NotNull(home);
        Assert.Equal("Marina", home.UserName);
        Assert.Equal(new HomeStreakDto(12, 25, 2), home.Streak);
        Assert.NotNull(home.CurrentReading);
        Assert.Equal(current.Id, home.CurrentReading.UserBookId);
        Assert.Equal("Matt Haig", home.CurrentReading.AuthorName);
        Assert.Equal(45, home.CurrentReading.ProgressPercentage);
        Assert.Equal("Monday", home.WeeklyActivity.First().Day);
        Assert.Equal("Sunday", home.WeeklyActivity.Last().Day);
        Assert.Equal(10, home.WeeklyActivity[3].CompletedMinutes);
        Assert.Equal("Friday", Assert.Single(home.WeeklyActivity, day => day.IsToday).Day);
        Assert.Equal(2, home.WeeklyActivity.Count(day => day.Completed));
        Assert.Equal(18, home.DailyGoal.CompletedMinutes);
        Assert.Equal(60, home.DailyGoal.ProgressPercentage);
        Assert.Equal(12, home.DailyGoal.RemainingMinutes);

        current.ReadingStatus = ReadingStatus.Finished;
        await database.SaveChangesAsync();
        var updated = await reader.GetFromJsonAsync<HomeDto>("home?timeZoneId=UTC");
        Assert.Equal(28, updated!.DailyGoal.CompletedMinutes);
        Assert.Equal(older.Id, updated.CurrentReading!.UserBookId);
        Assert.Null(updated.CurrentReading.ProgressPercentage);

        var newBook = AddBook(user, "Ainda sem sessão", 400);
        older.ReadingStatus = ReadingStatus.Paused;
        user.UserReadingGoal.DailyReadingMinutes = 15;
        await database.SaveChangesAsync();
        var newReading = await reader.GetFromJsonAsync<HomeDto>("home");
        Assert.Equal(newBook.Id, newReading!.CurrentReading!.UserBookId);
        Assert.Equal(15, newReading.DailyGoal.TargetMinutes);
        Assert.True(newReading.DailyGoal.Completed);
    }
}
