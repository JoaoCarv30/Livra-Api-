using Domain.Enums;

namespace Domain.Entities;

public sealed class Post : Entity
{
    public Guid UserId { get; set; }
    public Guid BookId { get; set; }
    public string Content { get; set; } = null!;
    public PostType Type { get; set; }
    public decimal? Rating { get; set; }
    public bool HasSpoiler { get; set; }

    public User User { get; set; } = null!;
    public Book Book { get; set; } = null!;
    public ICollection<User> LikedBy { get; set; } = [];
    public ICollection<Comment> Comments { get; set; } = [];
}
