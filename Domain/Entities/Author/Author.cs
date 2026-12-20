namespace Domain.Entities;

public sealed class Author : IEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public string? Biography { get; set; }
    public DateOnly CreatedAt { get; set; }

    public ICollection<Book> Books { get; set; } = [];
}
