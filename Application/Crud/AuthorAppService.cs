using System.ComponentModel.DataAnnotations;
using Domain.Entities;
using Domain.Enums;
using Domain.Services;

namespace Application.Crud;

public sealed record AuthorInput(
    [Required] string Name,
    string? Biography,
    string? SourceId = null,
    SourceEnum Source = SourceEnum.Manual);

public sealed record AuthorDto(
    Guid Id,
    string Name,
    string? Biography,
    DateOnly CreatedAt,
    string? SourceId,
    SourceEnum Source);

public sealed class AuthorAppService(AuthorService service)
    : CrudAppService<Author, AuthorInput, AuthorDto>(service)
{
    protected override AuthorDto ToDto(Author item) => new(
        item.Id, item.Name, item.Biography, item.CreatedAt, item.SourceId, item.Source);

    protected override void Apply(AuthorInput input, Author item, bool creating)
    {
        item.Name = input.Name.Trim();
        item.Biography = input.Biography?.Trim();
        item.SourceId = input.SourceId?.Trim();
        item.Source = input.Source;
    }
}
