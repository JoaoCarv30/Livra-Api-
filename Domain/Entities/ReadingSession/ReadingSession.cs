namespace Domain.Entities;

public sealed class ReadingSession : IEntity
{
    public Guid Id { get; set; }
    public Guid UserBookId { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
    public int? StartPage { get; set; }
    public int? EndPage { get; set; }

    public UserBook UserBook { get; set; } = null!;
}
