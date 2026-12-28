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

public sealed class BookService(IRepository<Book> repository, IValidator<Book> validator,
    IBookDetailsRepository bookDetailsRepository)
    : CrudService<Book>(repository, validator)
{
    public Task<IReadOnlyList<DiscoverBook>> Discover(Guid actor, string? title, int offset, int limit,
        CancellationToken cancellationToken) => bookDetailsRepository.Discover(actor, title, offset, limit, cancellationToken);

    public async Task<BookDetails> GetDetails(Guid actor, Guid bookId, CancellationToken cancellationToken) =>
        await bookDetailsRepository.GetDetails(bookId, actor, cancellationToken) ?? throw new ResourceNotFoundException();

    public Task<Book?> FindByTitle(string title, CancellationToken cancellationToken)
    {
        var normalizedTitle = title.Trim().ToUpperInvariant();
        return FindFirst(book => book.Title.Trim().ToUpper() == normalizedTitle, cancellationToken);
    }

    public Task<Book?> FindBySource(SourceEnum source, string sourceId, CancellationToken cancellationToken)
    {
        return FindFirst(book => book.Source == source && book.SourceId == sourceId, cancellationToken);
    }
}

public sealed class UserBookService(IRepository<UserBook> repository, IValidator<UserBook> validator,
    IUserBookLibraryRepository libraryRepository)
    : CrudService<UserBook>(repository, validator)
{
    public Task<IReadOnlyList<UserBookLibraryEntry>> FilterLibrary(Guid actor, string? search,
        ReadingStatus? readingStatus, int offset, int limit, CancellationToken cancellationToken) =>
        libraryRepository.Filter(actor, search, readingStatus, offset, limit, cancellationToken);

    public Task<IReadOnlyList<UserBook>> GetByUserId(Guid actor, Guid userId, CancellationToken cancellationToken)
    {
        if (actor != userId)
        {
            throw new ResourceNotFoundException();
        }

        return List(userId, 0, int.MaxValue, cancellationToken);
    }

    protected override Expression<Func<UserBook, bool>> ReadScope(Guid actor) => x => x.UserId == actor;
    protected override void Prepare(UserBook item, Guid actor, bool creating)
    {
        item.UserId = actor;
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
    }
}

public sealed class CommentService(IRepository<Comment> repository, IValidator<Comment> validator)
    : CrudService<Comment>(repository, validator)
{
    protected override Expression<Func<Comment, bool>> WriteScope(Guid actor) => x => x.UserId == actor;
    protected override void Prepare(Comment item, Guid actor, bool creating)
    {
        item.UserId = actor;
    }
}
