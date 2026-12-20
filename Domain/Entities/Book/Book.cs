namespace Domain.Entities;

public sealed class Book : IEntity
{
    public Guid Id { get; set; }
    public Guid AuthorId { get; set; }
    public Guid PublisherId { get; set; }
    public string Title { get; set; } = null!;
    public string? Subtitle { get; set; }
    public string? Description { get; set; }
    public string? CoverImageUrl { get; set; }
    public int? PageCount { get; set; }
    public DateOnly? PublishedDate { get; set; }
    public string? Language { get; set; }
    public DateOnly CreatedAt { get; set; }

    public Author Author { get; set; } = null!;
    public Publisher Publisher { get; set; } = null!;
    public ICollection<UserBook> UserBooks { get; set; } = [];
    public ICollection<Post> Posts { get; set; } = [];
}
