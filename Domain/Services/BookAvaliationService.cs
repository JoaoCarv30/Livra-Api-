using System.Linq.Expressions;
using Domain.Entities;
using Domain.Repositories;
using Domain.Validators;

namespace Domain.Services;

public sealed class BookAvaliationService(IRepository<BookAvaliation> repository, IValidator<BookAvaliation> validator)
    : CrudService<BookAvaliation>(repository, validator)
{
    protected override Expression<Func<BookAvaliation, bool>> ReadScope(Guid actor) => BookAvaliation.VisibleTo(actor);

    protected override Expression<Func<BookAvaliation, bool>> WriteScope(Guid actor) => x => x.UserId == actor;

    protected override void Prepare(BookAvaliation item, Guid actor, bool creating)
    {
        item.UserId = actor;
    }
}
