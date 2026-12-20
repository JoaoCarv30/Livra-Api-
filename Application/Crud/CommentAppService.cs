using System.ComponentModel.DataAnnotations;
using Domain.Entities;
using Domain.Services;

namespace Application.Crud;

public sealed record CommentInput(
    Guid PostId,
    Guid? ParentCommentId,
    [Required] string Content);

public sealed record CommentDto(
    Guid Id,
    Guid PostId,
    Guid? ParentCommentId,
    string Content,
    Guid UserId,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed class CommentAppService(CommentService service)
    : CrudAppService<Comment, CommentInput, CommentDto>(service)
{
    protected override CommentDto ToDto(Comment item) => new(
        item.Id, item.PostId, item.ParentCommentId, item.Content, item.UserId, item.CreatedAt, item.UpdatedAt);

    protected override void Apply(CommentInput input, Comment item, bool creating)
    {
        if (!creating && (item.PostId != input.PostId || item.ParentCommentId != input.ParentCommentId))
            throw new ValidationException("Não é possível alterar o post ou o comentário pai após a criação.");
        item.PostId = input.PostId;
        item.ParentCommentId = input.ParentCommentId;
        item.Content = input.Content.Trim();
    }
}
