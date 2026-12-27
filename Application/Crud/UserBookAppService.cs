using System.ComponentModel.DataAnnotations;
using Domain.Entities;
using Domain.Enums;
using Domain.Repositories;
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

public sealed class UserBookFilterDto
{
    public string? Search { get; set; }

    [EnumDataType(typeof(ReadingStatus))]
    public ReadingStatus? ReadingStatus { get; set; }

    [Range(0, int.MaxValue)]
    public int Offset { get; set; }

    [Range(1, 100)]
    public int Limit { get; set; } = 25;
}

public sealed record UserBookLibraryDto(Guid Id, Guid BookId, string BookTitle, string Author,
    ReadingStatus ReadingStatus, int PagesRead, int? TotalPages, string? CoverImageSourceUrl,
    string? CoverImageObjectKey)
{
    public int? ProgressPercentage => TotalPages is > 0
        ? (int)Math.Round(Math.Clamp(PagesRead * 100m / TotalPages.Value, 0m, 100m),
            MidpointRounding.AwayFromZero)
        : null;
}

public sealed class UserBookAppService : CrudAppService<UserBook, UserBookInput, UserBookDto>
{
    private readonly UserBookService userBookService;

    private readonly IUserBookLibraryRepository libraryRepository;

    public UserBookAppService(UserBookService userBookService, IUserBookLibraryRepository libraryRepository)
        : base(userBookService)
    {
        this.userBookService = userBookService;
        this.libraryRepository = libraryRepository;
    }

    public async Task<IReadOnlyList<UserBookLibraryDto>> Filter(Guid actor, UserBookFilterDto filter,
        CancellationToken cancellationToken)
    {
        var entries = await libraryRepository.Filter(actor, filter.Search, filter.ReadingStatus,
            filter.Offset, filter.Limit, cancellationToken);
        return entries.Select(entry => new UserBookLibraryDto(entry.Id, entry.BookId, entry.BookTitle,
            entry.Author, entry.ReadingStatus, entry.PagesRead, entry.TotalPages, entry.CoverImageSourceUrl,
            entry.CoverImageObjectKey)).ToList();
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
