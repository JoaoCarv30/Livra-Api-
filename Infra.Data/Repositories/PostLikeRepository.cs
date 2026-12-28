using Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Infra.Data.Repositories;

public sealed class PostLikeRepository(BaseContext db) : IPostLikeRepository
{
    public async Task<bool> SetLike(Guid actor, Guid postId, bool liked, CancellationToken ct)
    {
        var post = await db.Posts.Include(p => p.LikedBy.Where(u => u.Id == actor))
            .SingleOrDefaultAsync(p => p.Id == postId, ct);
        if (post is null) return false;

        var existing = post.LikedBy.FirstOrDefault(u => u.Id == actor);
        if (liked == (existing is not null)) return true;

        if (liked)
        {
            var user = await db.Users.FindAsync([actor], ct);
            if (user is null) return false;
            post.LikedBy.Add(user);
        }
        else
        {
            post.LikedBy.Remove(existing!);
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (liked && ex.InnerException is Npgsql.PostgresException
            { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation, ConstraintName: "PK_PostLikes" })
        {
            // Another request already created this like.
        }
        catch (DbUpdateConcurrencyException) when (!liked)
        {
            // Another request already removed this like.
        }
        return true;
    }
}
