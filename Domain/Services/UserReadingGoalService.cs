using System.Linq.Expressions;
using Domain.Entities;
using Domain.Repositories;
using Domain.Validators;

namespace Domain.Services;

public sealed class UserReadingGoalService(IRepository<UserReadingGoal> repository,
    IValidator<UserReadingGoal> validator, ReadingActivityService readingActivityService, TimeProvider clock)
    : CrudService<UserReadingGoal>(repository, validator)
{
    protected override Expression<Func<UserReadingGoal, bool>> ReadScope(Guid actor)
    {
        return goal => goal.UserId == actor;
    }

    protected override void Prepare(UserReadingGoal goal, Guid actor, bool creating)
    {
        goal.UserId = actor;
    }

    public async Task<(UserReadingGoal Goal, int CompletedMinutes)> GetByUserId(
        Guid actor, Guid userId, TimeZoneInfo timeZone, CancellationToken cancellationToken)
    {
        if (actor != userId)
        {
            throw new ResourceNotFoundException();
        }

        var goal = await FindFirst(ReadScope(actor), cancellationToken) ?? throw new ResourceNotFoundException();
        var now = clock.GetUtcNow();
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, timeZone).Date);
        var activity = await readingActivityService.GetActivity(actor, today, 1, now, timeZone, cancellationToken);
        return (goal, (int)activity.Single().ReadingTime.TotalMinutes);
    }
}
