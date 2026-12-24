using System.ComponentModel.DataAnnotations;
using Domain.Entities;
using Domain.Enums;
using Domain.Services;

namespace Application.Crud;

public sealed record PublisherInput(
    [Required] string Name,
    string? Cnpj,
    string? SourceId = null,
    SourceEnum Source = SourceEnum.Manual);

public sealed record PublisherDto(
    Guid Id,
    string Name,
    string? Cnpj,
    string? SourceId,
    SourceEnum Source);

public sealed class PublisherAppService(PublisherService service)
    : CrudAppService<Publisher, PublisherInput, PublisherDto>(service)
{
    protected override PublisherDto ToDto(Publisher item) => new(
        item.Id, item.Name, item.Cnpj, item.SourceId, item.Source);

    protected override void Apply(PublisherInput input, Publisher item, bool creating)
    {
        item.Name = input.Name.Trim();
        item.Cnpj = input.Cnpj?.Trim();
        item.SourceId = input.SourceId?.Trim();
        item.Source = input.Source;
    }
}
