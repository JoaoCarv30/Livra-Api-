using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infra.Data.Mappings;

public sealed class UserReadingGoalMap : IEntityTypeConfiguration<UserReadingGoal>
{
    public void Configure(EntityTypeBuilder<UserReadingGoal> builder)
    {
        builder.ToTable(nameof(UserReadingGoal), table =>
        {
            table.HasCheckConstraint("CK_UserReadingGoal_DailyReadingMinutes",
                $"\"DailyReadingMinutes\" BETWEEN 1 AND {UserReadingGoal.MaximumDailyMinutes}");
        });
        builder.HasKey(goal => goal.Id);
        builder.Property(goal => goal.DailyReadingMinutes).HasDefaultValue(UserReadingGoal.DefaultDailyMinutes);

        builder.HasOne(goal => goal.User)
            .WithOne(user => user.UserReadingGoal)
            .HasForeignKey<UserReadingGoal>(goal => goal.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
