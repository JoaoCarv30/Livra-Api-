using System.Linq.Expressions;
using Domain.Entities;
using Domain.Repositories;
using Domain.Validators;

namespace Domain.Services;

public sealed class AccountTypeService(IRepository<AccountType> repository, IValidator<AccountType> validator)
    : CrudService<AccountType>(repository, validator)
{
    protected override void BeforeDelete(AccountType item)
    {
        if (item.Id == AccountType.FreeId) throw new ConflictException("O cadastro depende do tipo gratuito.");
    }
}

public sealed class AuthorService(IRepository<Author> repository, IValidator<Author> validator)
    : CrudService<Author>(repository, validator)
{
    protected override void Prepare(Author item, Guid actor, bool creating)
    {
        if (creating) item.CreatedAt = DateOnly.FromDateTime(DateTime.UtcNow);
    }
}

public sealed class PublisherService(IRepository<Publisher> repository, IValidator<Publisher> validator)
    : CrudService<Publisher>(repository, validator);

public sealed class BookService(IRepository<Book> repository, IValidator<Book> validator)
    : CrudService<Book>(repository, validator)
{
    protected override void Prepare(Book item, Guid actor, bool creating)
    {
        if (creating) item.CreatedAt = DateOnly.FromDateTime(DateTime.UtcNow);
    }
}

public sealed class UserBookService(IRepository<UserBook> repository, IValidator<UserBook> validator)
    : CrudService<UserBook>(repository, validator)
{
    protected override Expression<Func<UserBook, bool>> ReadScope(Guid actor) => x => x.UserId == actor;
    protected override void Prepare(UserBook item, Guid actor, bool creating)
    {
        item.UserId = actor;
        item.UpdatedAt = DateTime.UtcNow;
        if (creating) item.CreatedAt = item.UpdatedAt;
    }
}

public sealed class ReadingSessionService(IRepository<ReadingSession> repository, IValidator<ReadingSession> validator)
    : CrudService<ReadingSession>(repository, validator)
{
    protected override Expression<Func<ReadingSession, bool>> ReadScope(Guid actor) => x => x.UserBook.UserId == actor;
}

public sealed class PostService(IRepository<Post> repository, IValidator<Post> validator)
    : CrudService<Post>(repository, validator)
{
    protected override Expression<Func<Post, bool>> WriteScope(Guid actor) => x => x.UserId == actor;
    protected override void Prepare(Post item, Guid actor, bool creating)
    {
        item.UserId = actor;
        if (creating) item.CreatedAt = DateTime.UtcNow;
        else item.UpdatedAt = DateTime.UtcNow;
    }
}

public sealed class CommentService(IRepository<Comment> repository, IValidator<Comment> validator)
    : CrudService<Comment>(repository, validator)
{
    protected override Expression<Func<Comment, bool>> WriteScope(Guid actor) => x => x.UserId == actor;
    protected override void Prepare(Comment item, Guid actor, bool creating)
    {
        item.UserId = actor;
        if (creating) item.CreatedAt = DateTime.UtcNow;
        else item.UpdatedAt = DateTime.UtcNow;
    }
}
