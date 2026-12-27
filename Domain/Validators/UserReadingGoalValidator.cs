using System.ComponentModel.DataAnnotations;
using Domain.Entities;
using Domain.Repositories;

namespace Domain.Validators;

public sealed class UserReadingGoalValidator(IRepository<UserReadingGoal> goals) : IValidator<UserReadingGoal>
{
    public async Task Validate(UserReadingGoal goal, Guid actor, CancellationToken cancellationToken)
    {
        if (goal.DailyReadingMinutes is < 1 or > UserReadingGoal.MaximumDailyMinutes)
        {
            throw new ValidationException("A meta diária deve estar entre 1 e 1440 minutos.");
        }

        var alreadyExists = await goals.Exists(existing => existing.UserId == actor && existing.Id != goal.Id,
            cancellationToken);
        if (alreadyExists)
        {
            throw new ConflictException("O usuário já possui uma meta diária de leitura.");
        }
    }
}
