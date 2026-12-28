using System.Linq.Expressions;
using Domain.Entities;
using Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Infra.Data.Repositories;

public sealed class ReaderProfileRepository(BaseContext db) : IReaderProfileRepository
{
    public Task<ReaderStats?> Stats(Guid id, Expression<Func<User, ReaderStats>> projection, CancellationToken ct) =>
        db.Users.Where(user => user.Id == id).Select(projection).SingleOrDefaultAsync(ct);

    public Task<ReaderReview?> LatestReview(Guid id, Expression<Func<BookAvaliation, bool>> visible, CancellationToken ct) =>
        db.BookAvaliations.Where(r => r.UserId == id).Where(visible)
            .OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
            .Select(r => new ReaderReview(new CommunityBook(r.BookId, r.Book.Title, r.Book.Author.Name,
                r.Book.CoverImageSourceUrl, r.Book.CoverImageObjectKey), r.Rating, r.Comment, r.HasSpoiler, r.CreatedAt))
            .FirstOrDefaultAsync(ct);

    public Task<ReaderReview?> LatestPost(Guid id, Expression<Func<Post, bool>> scope, CancellationToken ct) =>
        db.Posts.Where(p => p.UserId == id).Where(scope)
            .OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
            .Select(p => new ReaderReview(new CommunityBook(p.BookId, p.Book.Title, p.Book.Author.Name,
                p.Book.CoverImageSourceUrl, p.Book.CoverImageObjectKey), p.Rating, p.Content, p.HasSpoiler, p.CreatedAt))
            .FirstOrDefaultAsync(ct);
}
