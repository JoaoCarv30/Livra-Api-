using System.ComponentModel.DataAnnotations;
using Domain.Entities;
using Domain.Services;

namespace Application.Crud;

public sealed record ReadingSessionInput(
    Guid UserBookId,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt,
    int? StartPage,
    int? EndPage);

public sealed record ReadingSessionDto(
    Guid Id,
    Guid UserBookId,
    DateTime StartedAt,
    DateTime? FinishedAt,
    int? StartPage,
    int? EndPage);

public sealed class ReadingSessionAppService(ReadingSessionService service)
    : CrudAppService<ReadingSession, ReadingSessionInput, ReadingSessionDto>(service)
{
    protected override ReadingSessionDto ToDto(ReadingSession item) => new(
        item.Id, item.UserBookId, item.StartedAt, item.FinishedAt, item.StartPage, item.EndPage);

    protected override void Apply(ReadingSessionInput input, ReadingSession item, bool creating)
    {
        if (!creating && (item.UserBookId != input.UserBookId))
            throw new ValidationException("Não é possível alterar o vínculo com a biblioteca após a criação.");
        item.UserBookId = input.UserBookId;
        item.StartedAt = input.StartedAt.UtcDateTime;
        item.FinishedAt = input.FinishedAt?.UtcDateTime;
        item.StartPage = input.StartPage;
        item.EndPage = input.EndPage;
    }
}
