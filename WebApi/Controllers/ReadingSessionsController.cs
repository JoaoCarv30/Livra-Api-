using Application.Crud;
using Domain.Entities;
using WebApi.Controllers.Base;

namespace WebApi.Controllers;

public sealed class ReadingSessionsController(ReadingSessionAppService app)
    : CrudController<ReadingSession, ReadingSessionInput, ReadingSessionDto>(app)
{
}
