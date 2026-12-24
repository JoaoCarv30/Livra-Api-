using Domain.Enums;

namespace Domain.Entities;

public sealed class Author : IEntity
{
    public Guid Id { get; set; }

    public string Name { get; set; } = null!;
    public string? Biography { get; set; }

    public string? SourceId { get; set; }
    public SourceEnum Source { get; set; } = SourceEnum.Manual;

    public DateOnly CreatedAt { get; set; }

    public ICollection<Book> Books { get; set; } = [];
}
