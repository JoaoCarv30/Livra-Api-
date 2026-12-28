using Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Infra.Data.Repositories;

public sealed class BookDetailsRepository(BaseContext database) : IBookDetailsRepository
{
    public Task<BookDetails?> Get(Guid bookId, Guid userId, CancellationToken cancellationToken) =>
        database.Books.AsNoTracking()
            .Where(book => book.Id == bookId)
            .Select(book => new BookDetails(book.Id, book.Title, book.Author.Name, book.Description,
                book.CoverImageSourceUrl, book.CoverImageObjectKey, book.PageCount, book.AverageRating,
                book.UserBooks.Where(entry => entry.UserId == userId)
                    .OrderByDescending(entry => entry.UpdatedAt)
                    .ThenBy(entry => entry.Id)
                    .Select(entry => new BookReadingProgress(entry.Id, entry.ReadingStatus, entry.CurrentPage))
                    .FirstOrDefault(),
                book.Avaliations.OrderByDescending(review => review.CreatedAt)
                    .ThenBy(review => review.Id)
                    .Select(review => new BookReview(review.Id, review.User.Name, review.User.LastName,
                        review.Rating, review.Comment, review.CreatedAt))
                    .ToList()))
            .SingleOrDefaultAsync(cancellationToken);
}
