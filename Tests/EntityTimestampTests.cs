using Domain.Entities;
using Infra.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Tests;

public sealed class EntityTimestampTests
{
    [Fact]
    public void AllDomainEntitiesHaveRequiredTimestamps()
    {
        using var database = new BaseContext(new DbContextOptionsBuilder<BaseContext>().UseNpgsql().Options);
        var entities = typeof(Entity).Assembly.GetTypes()
            .Where(type => !type.IsAbstract && typeof(IEntity).IsAssignableFrom(type));

        foreach (var entity in entities)
        {
            if (entity != typeof(User))
            {
                Assert.True(typeof(Entity).IsAssignableFrom(entity));
            }

            var mapping = database.Model.FindEntityType(entity)!;
            Assert.Equal(nameof(IEntity.Id), Assert.Single(mapping.FindPrimaryKey()!.Properties).Name);
            foreach (var propertyName in new[] { nameof(IEntity.CreatedAt), nameof(IEntity.UpdatedAt) })
            {
                var property = mapping.FindProperty(propertyName)!;
                Assert.False(property.IsNullable);
                Assert.Equal("timestamp with time zone", property.GetColumnType());
                Assert.Equal("CURRENT_TIMESTAMP", property.GetDefaultValueSql());
            }
        }
    }

    [Fact]
    public async Task SavingChangesPreservesCreationAndUpdatesModificationTime()
    {
        using var database = new BaseContext(new DbContextOptionsBuilder<BaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var achievement = new Achievement { Name = "Primeira leitura" };
        var user = new User { Email = "reader@example.invalid", UserName = "reader" };
        database.AddRange(achievement, user);
        await database.SaveChangesAsync();

        var createdAt = achievement.CreatedAt;
        Assert.Equal(DateTimeKind.Utc, createdAt.Kind);
        Assert.Equal(createdAt, achievement.UpdatedAt);
        Assert.Equal(createdAt, user.CreatedAt);

        achievement.CreatedAt = DateTime.UnixEpoch;
        achievement.Description = "Termine um livro.";
        user.Name = "Leitor";
        var beforeUpdate = DateTime.UtcNow;
        database.SaveChanges();
        database.ChangeTracker.Clear();

        var savedAchievement = database.Achievements.Single();
        Assert.Equal(createdAt, savedAchievement.CreatedAt);
        Assert.True(savedAchievement.UpdatedAt >= beforeUpdate);
        Assert.Equal(savedAchievement.UpdatedAt, database.Users.Single().UpdatedAt);
    }
}
