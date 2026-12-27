namespace Domain.Entities;

public sealed class BookAvaliation : Entity
{
    public Guid UserId { get; set; }
    public Guid BookId { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }

    public User User { get; set; } = null!;
    public Book Book { get; set; } = null!;
}
