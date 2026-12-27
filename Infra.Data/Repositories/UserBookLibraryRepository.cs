using Domain.Enums;
using Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Infra.Data.Repositories;

public sealed class UserBookLibraryRepository(BaseContext database) : IUserBookLibraryRepository
{
    public async Task<IReadOnlyList<UserBookLibraryEntry>> Filter(Guid userId, string? search,
        ReadingStatus? readingStatus, int offset, int limit, CancellationToken cancellationToken)
    {
        var query = database.UserBooks.Where(entry => entry.UserId == userId);

        if (readingStatus.HasValue)
        {
            query = query.Where(entry => entry.ReadingStatus == readingStatus.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(entry => entry.Book.Title.ToLower().Contains(term) ||
                entry.Book.Author.Name.ToLower().Contains(term));
        }

        return await query.OrderByDescending(entry => entry.UpdatedAt)
            .ThenBy(entry => entry.Id)
            .Skip(offset)
            .Take(limit)
            .Select(entry => new UserBookLibraryEntry(entry.Id, entry.BookId, entry.Book.Title,
                entry.Book.Author.Name, entry.ReadingStatus, entry.CurrentPage, entry.Book.PageCount,
                entry.Book.CoverImageSourceUrl, entry.Book.CoverImageObjectKey))
            .ToListAsync(cancellationToken);
    }
}
