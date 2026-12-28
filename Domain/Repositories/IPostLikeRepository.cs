namespace Domain.Repositories;

public interface IPostLikeRepository
{
    Task<bool> SetLike(Guid actor, Guid postId, bool liked, CancellationToken ct);
}
