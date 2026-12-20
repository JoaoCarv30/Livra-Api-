using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infra.Data.Mappings;

public sealed class UserMap : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("User");

        builder.Property(x => x.Email).IsRequired();
        builder.Property(x => x.PhoneNumber).IsRequired(false);
        builder.Property(x => x.Name).IsRequired(false);
        builder.Property(x => x.LastName).IsRequired(false);

        builder.HasOne(x => x.AccountType)
            .WithMany(x => x.Users)
            .HasForeignKey(x => x.AccountTypeId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}
