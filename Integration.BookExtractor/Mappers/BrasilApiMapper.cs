using Domain.Enums;
using Integration.BookExtractor.Models.BrasilApi;
using Integration.BookExtractor.Models.Common;

namespace Integration.BookExtractor.Mappers;

internal static class BrasilApiMapper
{
    private const SourceEnum Source = SourceEnum.BrasilApi;

    public static BookExtractionDto Map(BookResponse response, string requestedIsbn)
    {
        var isbn = Bibliography.Isbn(response.Isbn, requestedIsbn.Length);
        if (isbn != requestedIsbn)
        {
            throw new InvalidDataException("A BrasilAPI retornou um ISBN diferente do solicitado.");
        }

        var authors = (response.Authors ?? []).OfType<string>()
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => new AuthorExtractionDto(null, Source, name.Trim()))
            .ToArray();

        return new BookExtractionDto(
            isbn, Source, response.Title, response.Subtitle, response.Synopsis,
            isbn.Length == 10 ? isbn : null, isbn.Length == 13 ? isbn : null,
            response.PageCount > 0 ? response.PageCount : null,
            PublishedDate: null, Language: null, CoverImageSourceUrl: response.CoverUrl,
            Authors: authors,
            Publishers: string.IsNullOrWhiteSpace(response.Publisher)
                ? [] : [new PublisherExtractionDto(null, Source, response.Publisher.Trim())]);
    }
}
