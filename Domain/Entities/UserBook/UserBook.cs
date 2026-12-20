using Domain.Enums;

namespace Domain.Entities;

public sealed class UserBook : Entity
{
    public Guid BookId { get; set; }
    public Guid UserId { get; set; }
    public ReadingStatus ReadingStatus { get; set; }
    public int CurrentPage { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? FinishedAt { get; set; }

    public Book Book { get; set; } = null!;
    public User User { get; set; } = null!;
    public ICollection<ReadingSession> ReadingSessions { get; set; } = [];
}
