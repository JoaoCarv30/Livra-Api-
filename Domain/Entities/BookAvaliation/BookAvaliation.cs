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

    public static Expression<Func<BookAvaliation, bool>> VisibleTo(Guid userId) =>
        review => review.Audience == BookAvaliationAudience.Public || review.UserId == userId ||
            (review.Audience == BookAvaliationAudience.FriendsOnly &&
                (review.User.SentFriendships.Any(f => f.ReceiverId == userId && f.Status == FriendshipStatus.Accepted) ||
                 review.User.ReceivedFriendships.Any(f => f.RequesterId == userId && f.Status == FriendshipStatus.Accepted)));

    public User User { get; set; } = null!;
    public Book Book { get; set; } = null!;
}
