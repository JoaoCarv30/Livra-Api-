using System.Linq.Expressions;
using Domain.Entities;
using Domain.Enums;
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
    public async Task<Author> FindOrStageForBook(Guid actor, string name, string? biography,
        SourceEnum source, string? sourceId, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(sourceId))
        {
            var matchingAuthor = await FindFirst(author => author.Source == source && author.SourceId == sourceId,
                cancellationToken);
            if (matchingAuthor != null)
            {
                return matchingAuthor;
            }
        }

        var normalizedName = name.Trim().ToUpperInvariant();
        var existingAuthor = await FindFirst(author => author.Name.Trim().ToUpper() == normalizedName &&
            (sourceId == null || author.Source != source || author.SourceId == null), cancellationToken);
        if (existingAuthor != null)
        {
            return existingAuthor;
        }

        return await StageCreation(actor, author =>
        {
            author.Name = name.Trim();
            author.Biography = biography;
            author.Source = source;
            author.SourceId = sourceId;
        }, cancellationToken);
    }

    protected override void Prepare(Author item, Guid actor, bool creating)
    {
        if (creating) item.CreatedAt = DateOnly.FromDateTime(DateTime.UtcNow);
    }
}

public sealed class PublisherService(IRepository<Publisher> repository, IValidator<Publisher> validator)
    : CrudService<Publisher>(repository, validator)
{
    public async Task<Publisher> FindOrStageForBook(Guid actor, string name, SourceEnum source,
        string? sourceId, CancellationToken cancellationToken)
    {
        var normalizedName = name.Trim().ToUpperInvariant();
        var existingPublisher = await FindFirst(publisher => publisher.Name.Trim().ToUpper() == normalizedName,
            cancellationToken);
        if (existingPublisher != null)
        {
            return existingPublisher;
        }

        return await StageCreation(actor, publisher =>
        {
            publisher.Name = name.Trim();
            publisher.Source = source;
            publisher.SourceId = sourceId;
        }, cancellationToken);
    }
}

public sealed class BookService(IRepository<Book> repository, IValidator<Book> validator)
    : CrudService<Book>(repository, validator)
{
    public Task<Book?> FindByTitle(string title, CancellationToken cancellationToken)
    {
        var normalizedTitle = title.Trim().ToUpperInvariant();
        return FindFirst(book => book.Title.Trim().ToUpper() == normalizedTitle, cancellationToken);
    }

    public Task<Book?> FindBySource(SourceEnum source, string sourceId, CancellationToken cancellationToken)
    {
        return FindFirst(book => book.Source == source && book.SourceId == sourceId, cancellationToken);
    }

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
