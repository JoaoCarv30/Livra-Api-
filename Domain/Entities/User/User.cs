using Microsoft.AspNetCore.Identity;

namespace Domain.Entities;

public sealed class User : IdentityUser<Guid>, IEntity
{
    public string? Name { get; set; }
    public string? LastName { get; set; }
    public Guid AccountTypeId { get; set; } = AccountType.FreeId;
    public DateTime DateRegister { get; set; } = DateTime.UtcNow;

    public AccountType AccountType { get; set; } = null!;
    public ICollection<UserBook> UserBooks { get; set; } = [];
    public ICollection<Post> Posts { get; set; } = [];
    public ICollection<Comment> Comments { get; set; } = [];
}
