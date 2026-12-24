using Domain.Enums;

namespace Domain.Entities;

public sealed class Publisher : IEntity
{
    public Guid Id { get; set; }

    public string Name { get; set; } = null!;
    public string? Cnpj { get; set; }

    public string? SourceId { get; set; }
    public SourceEnum Source { get; set; } = SourceEnum.Manual;

    public ICollection<Book> Books { get; set; } = [];
}
