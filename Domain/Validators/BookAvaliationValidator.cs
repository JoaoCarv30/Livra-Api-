using System.ComponentModel.DataAnnotations;
using Domain.Entities;
using Domain.Repositories;

namespace Domain.Validators;

public sealed class BookAvaliationValidator(IRepository<Book> books, IRepository<BookAvaliation> avaliations)
    : IValidator<BookAvaliation>
{
    public async Task Validate(BookAvaliation item, Guid actor, CancellationToken ct)
    {
        if (item.Rating is < 0 or > 5)
            throw new ValidationException("A nota deve estar entre 0 e 5.");
        if (!Enum.IsDefined(item.Audience))
            throw new ValidationException("Audiência inválida.");
        if (!await books.Exists(x => x.Id == item.BookId, ct))
            throw new ValidationException("Livro inexistente.");
        if (await avaliations.Exists(
            x => x.BookId == item.BookId && x.UserId == actor && x.Id != item.Id, ct))
            throw new ConflictException("Você já avaliou este livro.");
    }
}
