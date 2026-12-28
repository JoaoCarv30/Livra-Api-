using System.Linq.Expressions;
using Domain.Enums;

namespace Domain.Entities;

public sealed class BookAvaliation : Entity
{
    public Guid UserId { get; set; }
    public Guid BookId { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public bool HasSpoiler { get; set; }
    public BookAvaliationAudience Audience { get; set; } = BookAvaliationAudience.Public;

    // Friends-only reviews are restricted to the author until friendships are modeled.
    public static Expression<Func<BookAvaliation, bool>> VisibleTo(Guid userId) =>
        review => review.Audience == BookAvaliationAudience.Public || review.UserId == userId;

    public User User { get; set; } = null!;
    public Book Book { get; set; } = null!;
}
