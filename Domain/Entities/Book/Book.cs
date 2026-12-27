using Domain.Enums;

namespace Domain.Entities;

public sealed class Book : Entity
{
    public Guid AuthorId { get; set; }
    public Guid PublisherId { get; set; }

    public string Title { get; set; } = null!;
    public string? Subtitle { get; set; }
    public string? Description { get; set; }

    public string? Isbn10 { get; set; }
    public string? Isbn13 { get; set; }

    public string? CoverImageObjectKey { get; set; }
    public string? CoverImageSourceUrl { get; set; }

    public decimal? AverageRating { get; private set; }
    public int? PageCount { get; set; }
    public DateOnly? PublishedDate { get; set; }
    public string? Language { get; set; }

    public string? SourceId { get; set; }
    public SourceEnum Source { get; set; } = SourceEnum.Manual;

    public Author Author { get; set; } = null!;
    public Publisher Publisher { get; set; } = null!;
    public ICollection<UserBook> UserBooks { get; set; } = [];
    public ICollection<BookAvaliation> Avaliations { get; set; } = [];
    public ICollection<Post> Posts { get; set; } = [];
}
