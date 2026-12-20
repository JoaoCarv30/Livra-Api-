namespace Domain.Entities;

public sealed class AccountType : IEntity
{
    public static readonly Guid FreeId = new("b73b81ec-2a92-4c89-a911-5db1239ae031");

    public Guid Id { get; set; }
    public string Name { get; set; } = null!;

    public ICollection<User> Users { get; set; } = [];
}
