using Application.Crud;
using Domain.Entities;
using WebApi.Controllers.Base;

namespace WebApi.Controllers;

public sealed class CommentsController(CommentAppService app)
    : CrudController<Comment, CommentInput, CommentDto>(app)
{
}
