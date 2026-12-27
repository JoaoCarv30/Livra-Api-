using System.Linq.Expressions;
using Domain.Entities;
using Domain.Repositories;
using Domain.Validators;

namespace Domain.Services;

public sealed class AchievementService(IRepository<Achievement> repository, IValidator<Achievement> validator)
    : CrudService<Achievement>(repository, validator);

public sealed class UserStreakService(IRepository<UserStreak> repository, IValidator<UserStreak> validator)
    : CrudService<UserStreak>(repository, validator)
{
    protected override Expression<Func<UserStreak, bool>> ReadScope(Guid actor)
    {
        return streak => streak.UserId == actor;
    }

    // O CatalogController restringe os comandos de manutenção a administradores.
    protected override Expression<Func<UserStreak, bool>> WriteScope(Guid actor)
    {
        return streak => true;
    }

    public async Task<UserStreak> GetByUserId(Guid actor, Guid userId, CancellationToken cancellationToken)
    {
        if (actor != userId)
        {
            throw new ResourceNotFoundException();
        }

        var streak = await FindFirst(ReadScope(userId), cancellationToken);
        return streak ?? throw new ResourceNotFoundException();
    }
}

public sealed class UserAchievementService(IRepository<UserAchievement> repository, IValidator<UserAchievement> validator)
    : CrudService<UserAchievement>(repository, validator)
{
    protected override Expression<Func<UserAchievement, bool>> ReadScope(Guid actor)
    {
        return userAchievement => userAchievement.UserId == actor;
    }

    protected override Expression<Func<UserAchievement, bool>> WriteScope(Guid actor)
    {
        return userAchievement => true;
    }

    public async Task<IReadOnlyList<UserAchievement>> GetByUserId(Guid actor, Guid userId,
        CancellationToken cancellationToken)
    {
        if (actor != userId)
        {
            throw new ResourceNotFoundException();
        }

        return await List(userId, 0, int.MaxValue, cancellationToken);
    }
}
