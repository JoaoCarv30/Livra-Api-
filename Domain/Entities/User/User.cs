using Microsoft.AspNetCore.Identity;

namespace Domain.Entities;

public sealed class User : IdentityUser<Guid>, IEntity
{
    public string? Name { get; set; }
    public string? LastName { get; set; }
    public Guid AccountTypeId { get; set; } = AccountType.FreeId;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public AccountType AccountType { get; set; } = null!;
    public UserStreak? UserStreak { get; set; }
    public UserReadingGoal? UserReadingGoal { get; set; }
    public ICollection<UserBook> UserBooks { get; set; } = [];
    public ICollection<UserAchievement> UserAchievements { get; set; } = [];
    public ICollection<Friendship> SentFriendships { get; set; } = [];
    public ICollection<Friendship> ReceivedFriendships { get; set; } = [];
    public ICollection<Post> Posts { get; set; } = [];
    public ICollection<Comment> Comments { get; set; } = [];
}
