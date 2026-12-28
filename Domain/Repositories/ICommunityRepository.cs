using Domain.Enums;

namespace Domain.Repositories;

public sealed record CommunityBook(Guid Id, string Title, string Author, string? CoverImageSourceUrl,
    string? CoverImageObjectKey);

public sealed record CommunityPost(Guid Id, ReaderSummary User, CommunityBook Book, PostType Type,
    decimal? Rating, string Content, bool HasSpoiler, DateTime CreatedAt, int LikeCount,
    bool LikedByMe, int CommentCount);

public interface ICommunityRepository
{
    Task<List<CommunityPost>> Feed(Guid actor, int offset, int limit, CancellationToken ct);
    Task<List<CommunityComment>> Comments(Guid postId, int offset, int limit, CancellationToken ct);
}

public sealed record CommunityComment(Guid Id, Guid? ParentCommentId, ReaderSummary User, string Content, DateTime CreatedAt);
