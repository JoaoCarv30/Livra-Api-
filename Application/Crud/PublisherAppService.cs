using System.ComponentModel.DataAnnotations;
using Domain.Entities;
using Domain.Services;

namespace Application.Crud;

public sealed record PublisherInput(
    [Required] string Name,
    string? Cnpj);

public sealed record PublisherDto(
    Guid Id,
    string Name,
    string? Cnpj);

public sealed class PublisherAppService(PublisherService service)
    : CrudAppService<Publisher, PublisherInput, PublisherDto>(service)
{
    protected override PublisherDto ToDto(Publisher item) => new(
        item.Id, item.Name, item.Cnpj);

    protected override void Apply(PublisherInput input, Publisher item, bool creating)
    {
        item.Name = input.Name.Trim();
        item.Cnpj = input.Cnpj?.Trim();
    }
}
