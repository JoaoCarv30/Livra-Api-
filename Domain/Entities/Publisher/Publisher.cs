namespace Domain.Entities;

public sealed class Publisher
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public string? Cnpj { get; set; }

    public ICollection<Book> Books { get; set; } = [];
}
