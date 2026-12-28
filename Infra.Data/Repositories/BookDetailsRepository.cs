using Domain.Entities;
using Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Infra.Data.Repositories;

public sealed class BookDetailsRepository(BaseContext database) : IBookDetailsRepository
{
    public async Task<IReadOnlyList<DiscoverBook>> Discover(Guid userId, string? title, int offset, int limit,
        CancellationToken cancellationToken)
    {
        var query = database.Books.AsNoTracking().Where(book => !book.UserBooks.Any(entry => entry.UserId == userId));
        if (!string.IsNullOrWhiteSpace(title))
        {
            var term = title.Trim().ToLowerInvariant();
            query = query.Where(book => book.Title.ToLower().Contains(term));
        }

        return await query.OrderBy(book => book.Title).ThenBy(book => book.Id)
            .Skip(offset).Take(limit)
            .Select(book => new DiscoverBook(book.Id, book.Title, book.Author.Name,
                book.CoverImageSourceUrl, book.CoverImageObjectKey))
            .ToListAsync(cancellationToken);
    }

    public Task<BookDetails?> GetDetails(Guid bookId, Guid userId, CancellationToken cancellationToken)
    {
        var visibleReviews = database.BookAvaliations.Where(BookAvaliation.VisibleTo(userId));

        return database.Books.AsNoTracking()
            .Where(book => book.Id == bookId)
            .Select(book => new BookDetails(book.Id, book.Title, book.Author.Name, book.Description,
                book.CoverImageSourceUrl, book.CoverImageObjectKey, book.PageCount, book.AverageRating,
                book.UserBooks.Where(entry => entry.UserId == userId)
                    .OrderByDescending(entry => entry.UpdatedAt)
                    .ThenBy(entry => entry.Id)
                    .Select(entry => new BookReadingProgress(entry.Id, entry.ReadingStatus, entry.CurrentPage))
                    .FirstOrDefault(),
                visibleReviews.Where(review => review.BookId == book.Id)
                    .OrderByDescending(review => review.CreatedAt)
                    .ThenBy(review => review.Id)
                    .Select(review => new BookReview(review.Id, review.User.Name, review.User.LastName,
                        review.Rating, review.Comment, review.CreatedAt, review.HasSpoiler, review.Audience))
                    .ToList()))
            .SingleOrDefaultAsync(cancellationToken);
    }
}
