using System.ComponentModel.DataAnnotations;
using Domain.Entities;
using Domain.Enums;
using Domain.Services;

namespace Application.Crud;

public sealed record UserBookInput(
    Guid BookId,
    ReadingStatus ReadingStatus,
    int CurrentPage,
    DateTimeOffset? StartedAt,
    DateTimeOffset? FinishedAt);

public sealed record UserBookDto(
    Guid Id,
    Guid BookId,
    ReadingStatus ReadingStatus,
    int CurrentPage,
    DateTime? StartedAt,
    DateTime? FinishedAt,
    Guid UserId,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed class UserBookAppService : CrudAppService<UserBook, UserBookInput, UserBookDto>
{
    private readonly UserBookService userBookService;

    public UserBookAppService(UserBookService userBookService) : base(userBookService)
    {
        this.userBookService = userBookService;
    }

    public async Task<IReadOnlyList<UserBookDto>> GetByUserId(Guid actor, Guid userId, CancellationToken cancellationToken)
    {
        var userBooks = await userBookService.GetByUserId(actor, userId, cancellationToken);
        return userBooks.Select(ToDto).ToList();
    }

    protected override UserBookDto ToDto(UserBook item) => new(
        item.Id, item.BookId, item.ReadingStatus, item.CurrentPage, item.StartedAt,
        item.FinishedAt, item.UserId, item.CreatedAt, item.UpdatedAt);

    protected override void Apply(UserBookInput input, UserBook item, bool creating)
    {
        if (!creating && (item.BookId != input.BookId))
            throw new ValidationException("Não é possível alterar o livro após a criação.");
        item.BookId = input.BookId;
        item.ReadingStatus = input.ReadingStatus;
        item.CurrentPage = input.CurrentPage;
        item.StartedAt = input.StartedAt?.UtcDateTime;
        item.FinishedAt = input.FinishedAt?.UtcDateTime;
    }
}
