using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infra.Data.Mappings;

public sealed class UserAchievementMap : IEntityTypeConfiguration<UserAchievement>
{
    public void Configure(EntityTypeBuilder<UserAchievement> builder)
    {
        builder.ToTable(nameof(UserAchievement));
        builder.HasKey(userAchievement => userAchievement.Id);
        builder.Property(userAchievement => userAchievement.UnlockedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasIndex(userAchievement => new { userAchievement.UserId, userAchievement.AchievementId })
            .IsUnique();

        builder.HasOne(userAchievement => userAchievement.User)
            .WithMany(user => user.UserAchievements)
            .HasForeignKey(userAchievement => userAchievement.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(userAchievement => userAchievement.Achievement)
            .WithMany(achievement => achievement.UserAchievements)
            .HasForeignKey(userAchievement => userAchievement.AchievementId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
