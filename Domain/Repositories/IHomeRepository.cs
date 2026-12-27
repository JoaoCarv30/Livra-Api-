namespace Domain.Repositories;

public sealed record HomeProfile(string? Name, int CurrentStreak, int LongestStreak,
    int AvailableFreezes, int DailyReadingMinutes);

public sealed record CurrentReading(Guid UserBookId, Guid BookId, string Title, string AuthorName,
    string? CoverImageSourceUrl, string? CoverImageObjectKey, int CurrentPage, int? PageCount)
{
    public int? ProgressPercentage
    {
        get
        {
            if (PageCount is not > 0)
            {
                return null;
            }

            return (int)Math.Clamp(CurrentPage * 100L / PageCount.Value, 0, 100);
        }
    }
}

public interface IHomeRepository
{
    Task<HomeProfile?> GetProfile(Guid userId, CancellationToken cancellationToken);
    Task<CurrentReading?> GetCurrentReading(Guid userId, DateTime currentTime, CancellationToken cancellationToken);
}
