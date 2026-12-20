using Domain.Enums;

namespace Domain.Entities;

public sealed class Post : IEntity
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid BookId { get; set; }
    public string Content { get; set; } = null!;
    public PostType Type { get; set; }
    public int? Rating { get; set; }
    public bool HasSpoiler { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public User User { get; set; } = null!;
    public Book Book { get; set; } = null!;
    public ICollection<Comment> Comments { get; set; } = [];
}
