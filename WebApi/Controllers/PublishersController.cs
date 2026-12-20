using Application.Crud;
using Domain.Entities;
using WebApi.Controllers.Base;

namespace WebApi.Controllers;

public sealed class PublishersController(PublisherAppService app)
    : CatalogController<Publisher, PublisherInput, PublisherDto>(app)
{
}
