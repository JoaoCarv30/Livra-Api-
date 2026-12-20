using Application.Crud;
using Domain.Entities;
using WebApi.Controllers.Base;

namespace WebApi.Controllers;

public sealed class PostsController(PostAppService app)
    : CrudController<Post, PostInput, PostDto>(app)
{
}
