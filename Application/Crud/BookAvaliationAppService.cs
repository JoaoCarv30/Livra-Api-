using System.ComponentModel.DataAnnotations;
using Domain.Entities;
using Domain.Enums;
using Domain.Services;

namespace Application.Crud;

public sealed record BookAvaliationInput(Guid BookId, [Required, Range(0, 5)] int? Rating, string? Comment,
    bool? HasSpoiler = null, [EnumDataType(typeof(BookAvaliationAudience))] BookAvaliationAudience? Audience = null);

public sealed record BookAvaliationDto(Guid Id, Guid UserId, Guid BookId, int Rating, string? Comment,
    DateTime CreatedAt, DateTime UpdatedAt, bool HasSpoiler, BookAvaliationAudience Audience);

public sealed class BookAvaliationAppService(BookAvaliationService service)
    : CrudAppService<BookAvaliation, BookAvaliationInput, BookAvaliationDto>(service)
{
    protected override BookAvaliationDto ToDto(BookAvaliation item) => new(
        item.Id, item.UserId, item.BookId, item.Rating, item.Comment, item.CreatedAt, item.UpdatedAt,
        item.HasSpoiler, item.Audience);

    protected override void Apply(BookAvaliationInput input, BookAvaliation item, bool creating)
    {
        if (!creating && item.BookId != input.BookId)
            throw new ValidationException("Não é possível alterar o livro da avaliação.");

        item.BookId = input.BookId;
        item.Rating = input.Rating ?? throw new ValidationException("Informe a nota.");
        item.Comment = string.IsNullOrWhiteSpace(input.Comment) ? null : input.Comment.Trim();
        item.HasSpoiler = input.HasSpoiler ?? item.HasSpoiler;
        item.Audience = input.Audience ?? item.Audience;
    }
}
