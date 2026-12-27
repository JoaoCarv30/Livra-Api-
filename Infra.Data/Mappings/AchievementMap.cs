using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infra.Data.Mappings;

public sealed class AchievementMap : IEntityTypeConfiguration<Achievement>
{
    public void Configure(EntityTypeBuilder<Achievement> builder)
    {
        builder.ToTable(nameof(Achievement));
        builder.HasKey(achievement => achievement.Id);
        builder.Property(achievement => achievement.Name).IsRequired();
        builder.Property(achievement => achievement.Description).IsRequired(false);
        builder.Property(achievement => achievement.SkillLevel)
            .HasConversion<EnumNameConverter<SkillLevel>>()
            .HasDefaultValue(SkillLevel.Bronze)
            .IsRequired();
    }
}
