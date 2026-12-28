using Domain.Enums;

namespace Domain.Entities;

public sealed class Friendship : Entity
{
    public Guid RequesterId { get; set; }
    public Guid ReceiverId { get; set; }
    public FriendshipStatus Status { get; set; } = FriendshipStatus.Pending;
    public DateTime? AcceptedAt { get; set; }
    public User Requester { get; set; } = null!;
    public User Receiver { get; set; } = null!;
}
