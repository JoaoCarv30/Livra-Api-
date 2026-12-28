using Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Infra.Data.Repositories;

public sealed class CommunityRepository(BaseContext db) : ICommunityRepository
{
    public Task<List<CommunityPost>> Feed(Guid actor, int offset, int limit, CancellationToken ct) =>
        db.Posts.AsNoTracking()
            .OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
            .Skip(offset).Take(limit)
            .Select(p => new CommunityPost(p.Id,
                new ReaderSummary(p.UserId, p.User.Name, p.User.LastName),
                new CommunityBook(p.BookId, p.Book.Title, p.Book.Author.Name,
                    p.Book.CoverImageSourceUrl, p.Book.CoverImageObjectKey),
                p.Type, p.Rating, p.Content, p.HasSpoiler, p.CreatedAt,
                p.LikedBy.Count, p.LikedBy.Any(u => u.Id == actor), p.Comments.Count))
            .ToListAsync(ct);

    public Task<List<CommunityComment>> Comments(Guid postId, int offset, int limit, CancellationToken ct) =>
        db.Comments.AsNoTracking().Where(c => c.PostId == postId)
            .OrderBy(c => c.CreatedAt).ThenBy(c => c.Id)
            .Skip(offset).Take(limit)
            .Select(c => new CommunityComment(c.Id, c.ParentCommentId,
                new ReaderSummary(c.UserId, c.User.Name, c.User.LastName), c.Content, c.CreatedAt))
            .ToListAsync(ct);
}
