using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infra.Data.Mappings;

public sealed class UserStreakMap : IEntityTypeConfiguration<UserStreak>
{
    public void Configure(EntityTypeBuilder<UserStreak> builder)
    {
        builder.ToTable(nameof(UserStreak), table =>
        {
            table.HasCheckConstraint("CK_UserStreak_Counters",
                """
                "CurrentStreak" >= 0 AND "LongestStreak" >= "CurrentStreak" AND "AvailableFreezes" >= 0
                """);
        });
        builder.HasKey(streak => streak.Id);
        builder.Property(streak => streak.CurrentStreak).HasDefaultValue(0);
        builder.Property(streak => streak.LongestStreak).HasDefaultValue(0);
        builder.Property(streak => streak.AvailableFreezes).HasDefaultValue(0);
        builder.Property(streak => streak.LastReadingDate).HasColumnType("date");
        builder.Property(streak => streak.StreakStartedAt).HasColumnType("date");

        builder.HasOne(streak => streak.User)
            .WithOne(user => user.UserStreak)
            .HasForeignKey<UserStreak>(streak => streak.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
