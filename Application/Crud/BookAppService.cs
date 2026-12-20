using System.ComponentModel.DataAnnotations;
using Domain.Entities;
using Domain.Services;

namespace Application.Crud;

public sealed record BookInput(
    Guid AuthorId,
    Guid PublisherId,
    [Required] string Title,
    string? Subtitle,
    string? Description,
    string? CoverImageUrl,
    int? PageCount,
    DateOnly? PublishedDate,
    string? Language);

public sealed record BookDto(
    Guid Id,
    Guid AuthorId,
    Guid PublisherId,
    string Title,
    string? Subtitle,
    string? Description,
    string? CoverImageUrl,
    int? PageCount,
    DateOnly? PublishedDate,
    string? Language,
    DateOnly CreatedAt);

public sealed class BookAppService(BookService service)
    : CrudAppService<Book, BookInput, BookDto>(service)
{
    protected override BookDto ToDto(Book item) => new(
        item.Id, item.AuthorId, item.PublisherId, item.Title, item.Subtitle,
        item.Description, item.CoverImageUrl, item.PageCount, item.PublishedDate, item.Language,
        item.CreatedAt);

    protected override void Apply(BookInput input, Book item, bool creating)
    {
        item.AuthorId = input.AuthorId;
        item.PublisherId = input.PublisherId;
        item.Title = input.Title.Trim();
        item.Subtitle = input.Subtitle?.Trim();
        item.Description = input.Description?.Trim();
        item.CoverImageUrl = input.CoverImageUrl?.Trim();
        item.PageCount = input.PageCount;
        item.PublishedDate = input.PublishedDate;
        item.Language = input.Language?.Trim();
    }
}
