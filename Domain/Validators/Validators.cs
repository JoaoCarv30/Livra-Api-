using System.ComponentModel.DataAnnotations;
using Domain.Entities;
using Domain.Repositories;

namespace Domain.Validators;

public interface IValidator<in T>
{
    Task Validate(T item, Guid actor, CancellationToken ct);
}

public sealed class AccountTypeValidator : IValidator<AccountType>
{
    public Task Validate(AccountType item, Guid actor, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(item.Name)) throw new ValidationException("Informe o tipo de conta.");
        return Task.CompletedTask;
    }
}

public sealed class AuthorValidator : IValidator<Author>
{
    public Task Validate(Author item, Guid actor, CancellationToken ct)
    {
        if (!Enum.IsDefined(item.Source)) throw new ValidationException("Origem inválida.");
        if (string.IsNullOrWhiteSpace(item.Name)) throw new ValidationException("Informe o nome do autor.");
        return Task.CompletedTask;
    }
}

public sealed class PublisherValidator : IValidator<Publisher>
{
    public Task Validate(Publisher item, Guid actor, CancellationToken ct)
    {
        if (!Enum.IsDefined(item.Source)) throw new ValidationException("Origem inválida.");
        if (string.IsNullOrWhiteSpace(item.Name)) throw new ValidationException("Informe o nome da editora.");
        if (item.Cnpj is { } cnpj)
        {
            var value = cnpj.Replace(".", "").Replace("/", "").Replace("-", "").ToUpperInvariant();
            if (value.Length != 14 || !value.All(char.IsAsciiLetterOrDigit) || value.Distinct().Count() == 1 ||
                value[12] != CheckDigit(value[..12]) || value[13] != CheckDigit(value[..13]))
                throw new ValidationException("CNPJ inválido.");
            item.Cnpj = value;
        }
        return Task.CompletedTask;
    }

    private static char CheckDigit(string prefix)
    {
        var sum = prefix.Reverse().Select((c, i) => (c - '0') * (2 + i % 8)).Sum();
        var remainder = sum % 11;
        return (char)('0' + (remainder < 2 ? 0 : 11 - remainder));
    }
}

public sealed class BookValidator(IRepository<Author> authors, IRepository<Publisher> publishers,
    IRepository<UserBook> library, IRepository<ReadingSession> sessions) : IValidator<Book>
{
    public async Task Validate(Book book, Guid actor, CancellationToken ct)
    {
        if (!Enum.IsDefined(book.Source)) throw new ValidationException("Origem inválida.");
        if (string.IsNullOrWhiteSpace(book.Title) || book.PageCount is <= 0)
            throw new ValidationException("Informe título e, se preenchida, uma quantidade positiva de páginas.");
        if (book.CoverImageSourceUrl is { } url && (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            uri.Scheme is not ("http" or "https")))
            throw new ValidationException("URL de capa inválida.");
        if (!await authors.ExistsIncludingPending(book.AuthorId, ct) ||
            !await publishers.ExistsIncludingPending(book.PublisherId, ct))
            throw new ValidationException("Autor ou editora inexistente.");
        if (book.PageCount is int pages &&
            (await library.Exists(x => x.BookId == book.Id && x.CurrentPage > pages, ct) ||
             await sessions.Exists(x => x.UserBook.BookId == book.Id && (x.StartPage > pages || x.EndPage > pages), ct)))
            throw new ConflictException("Há leituras registradas além da quantidade de páginas informada.");
    }
}

public sealed class PostValidator(IRepository<Book> books) : IValidator<Post>
{
    public async Task Validate(Post item, Guid actor, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(item.Content) || !Enum.IsDefined(item.Type) || item.Rating is < 1 or > 5 ||
            item.Rating % 0.5m > 0)
            throw new ValidationException("Verifique o conteúdo, o tipo e a nota de 1 a 5.");
        if (!await books.Exists(x => x.Id == item.BookId, ct))
            throw new ValidationException("Livro inexistente.");
    }
}

public sealed class CommentValidator(IRepository<Post> posts, IRepository<Comment> comments) : IValidator<Comment>
{
    public async Task Validate(Comment item, Guid actor, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(item.Content)) throw new ValidationException("Informe o comentário.");
        if (!await posts.Exists(x => x.Id == item.PostId, ct)) throw new ValidationException("Post inexistente.");
        if (item.ParentCommentId is Guid parent &&
            !await comments.Exists(x => x.Id == parent && x.PostId == item.PostId, ct))
            throw new ValidationException("O comentário pai deve pertencer ao mesmo post.");
    }
}

public sealed class UserBookValidator(IRepository<Book> books, IRepository<UserBook> library) : IValidator<UserBook>
{
    public async Task Validate(UserBook item, Guid actor, CancellationToken ct)
    {
        if (!Enum.IsDefined(item.ReadingStatus) || item.StartedAt > item.FinishedAt)
            throw new ValidationException("Status ou período de leitura inválido.");
        var book = await books.Find(item.BookId, x => true, ct);
        if (book is null || item.CurrentPage < 0 || item.CurrentPage > book.PageCount)
            throw new ValidationException("Livro ou página inválida.");
        if (await library.Exists(x => x.Id != item.Id && x.UserId == actor && x.BookId == item.BookId, ct))
            throw new ConflictException("O livro já está na sua biblioteca.");
    }
}

public sealed class ReadingSessionValidator(IRepository<UserBook> library, IRepository<Book> books)
    : IValidator<ReadingSession>
{
    public async Task Validate(ReadingSession item, Guid actor, CancellationToken ct)
    {
        if (item.StartedAt == default || item.FinishedAt < item.StartedAt || item.StartPage is < 0 ||
            item.EndPage is < 0 || item.EndPage < item.StartPage)
            throw new ValidationException("Período ou intervalo de páginas inválido.");
        var entry = await library.Find(item.UserBookId, x => x.UserId == actor, ct)
            ?? throw new ValidationException("Livro fora da sua biblioteca.");
        var book = await books.Find(entry.BookId, x => true, ct);
        if (book is null || item.StartPage > book.PageCount || item.EndPage > book.PageCount)
            throw new ValidationException("Página fora dos limites do livro.");
    }
}
