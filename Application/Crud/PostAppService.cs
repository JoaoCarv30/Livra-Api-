using System.ComponentModel.DataAnnotations;
using Domain.Entities;
using Domain.Enums;
using Domain.Repositories;
using Domain.Services;

namespace Application.Crud;

public sealed record PostInput(
    Guid BookId,
    [Required] string Content,
    PostType Type,
    decimal? Rating,
    bool HasSpoiler);

public sealed record PostDto(
    Guid Id,
    Guid BookId,
    string Content,
    PostType Type,
    decimal? Rating,
    bool HasSpoiler,
    Guid UserId,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed class PostAppService(PostService service, IPostLikeRepository likes)
    : CrudAppService<Post, PostInput, PostDto>(service)
{
    protected override PostDto ToDto(Post item) => new(
        item.Id, item.BookId, item.Content, item.Type, item.Rating,
        item.HasSpoiler, item.UserId, item.CreatedAt, item.UpdatedAt);

    protected override void Apply(PostInput input, Post item, bool creating)
    {
        item.BookId = input.BookId;
        item.Content = input.Content.Trim();
        item.Type = input.Type;
        item.Rating = input.Rating;
        item.HasSpoiler = input.HasSpoiler;
    }

    public async Task SetLike(Guid actor, Guid postId, bool liked, CancellationToken ct)
    {
        if (!await likes.SetLike(actor, postId, liked, ct))
            throw new ResourceNotFoundException();
    }
}
