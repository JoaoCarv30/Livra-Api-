using System.Text.Json;
using Domain.Enums;
using Integration.BookExtractor.Models.Common;
using Integration.BookExtractor.Models.OpenLibrary;

namespace Integration.BookExtractor.Mappers;

internal static class OpenLibraryMapper
{
    private const SourceEnum Source = SourceEnum.OpenLibrary;

    private static string? Id(string? key) => key?.Split('/').Last();

    private static string? Cover(int?[]? covers) =>
        covers?.FirstOrDefault(c => c > 0) is int id
            ? $"https://covers.openlibrary.org/b/id/{id}-L.jpg?default=false" : null;

    private static string? Text(JsonElement field)
    {
        if (field.ValueKind == JsonValueKind.Object && field.TryGetProperty("value", out var value))
            field = value;
        return field.ValueKind == JsonValueKind.String ? field.GetString() : null;
    }

    private static AuthorExtractionDto[] Authors(Reference?[]? references) =>
        (references ?? []).OfType<Reference>().Select(r => r.Author ?? r)
            .Where(r => r.Key != null || r.Name != null)
            .Select(r => new AuthorExtractionDto(Id(r.Key), Source, r.Name)).ToArray();

    public static AuthorExtractionDto Map(Author author) =>
        new(Id(author.Key), Source, author.Name, Text(author.Bio));

    public static WorkExtractionDto Map(Work work)
    {
        var names = work.AuthorNames ?? [];
        var keys = work.AuthorKeys ?? [];
        var authors = Authors(work.Authors);
        if (authors.Length == 0)
            authors = Enumerable.Range(0, Math.Max(names.Length, keys.Length))
                .Select(i => new AuthorExtractionDto(Id(keys.ElementAtOrDefault(i)), Source, names.ElementAtOrDefault(i)))
                .Where(a => a.Name != null || a.SourceId != null).ToArray();

        return new(Id(work.Key) ?? throw new InvalidDataException("Obra sem identificador."),
            Source, work.Title, Text(work.Description), authors, Cover(work.Covers));
    }

    public static BookExtractionDto Map(Edition edition)
    {
        var id = Id(edition.Key);
        if (string.IsNullOrWhiteSpace(id) || !id.EndsWith('M'))
            throw new InvalidDataException("Identificador de edição inválido.");

        var isbn10 = edition.Isbn10?.Select(s => Bibliography.Isbn(s, 10)).FirstOrDefault(s => s != null);
        var isbn13 = edition.Isbn13?.Select(s => Bibliography.Isbn(s, 13)).FirstOrDefault(s => s != null);
        var isbn = isbn13 ?? isbn10;
        var image = Cover(edition.Covers) ??
            (isbn != null ? $"https://covers.openlibrary.org/b/isbn/{isbn}-L.jpg?default=false" : null);

        return new(id, Source, edition.Title, edition.Subtitle, Text(edition.Description),
            isbn10, isbn13, edition.Pages > 0 ? edition.Pages : null, Bibliography.Date(edition.Date),
            Id(edition.Languages?.FirstOrDefault(l => l?.Key != null)?.Key),
            image,
            Authors(edition.Authors), (edition.Publishers ?? []).OfType<string>()
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Select(p => new PublisherExtractionDto(null, Source, p)).ToArray(),
            Id(edition.Works?.FirstOrDefault(w => w?.Key != null)?.Key));
    }
}
