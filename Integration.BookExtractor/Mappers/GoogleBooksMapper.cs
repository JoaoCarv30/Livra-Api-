using Domain.Enums;
using Integration.BookExtractor.Models.Common;
using Integration.BookExtractor.Models.GoogleBooks;

namespace Integration.BookExtractor.Mappers;

internal static class GoogleBooksMapper
{
    private const SourceEnum Source = SourceEnum.GoogleBooks;

    public static BookExtractionDto Map(Volume volume)
    {
        if (string.IsNullOrWhiteSpace(volume.Id))
            throw new InvalidDataException("Volume sem identificador.");
        var info = volume.VolumeInfo;
        string? Isbn(int length) => info?.IndustryIdentifiers?
            .Where(i => i?.Type == $"ISBN_{length}")
            .Select(i => Bibliography.Isbn(i?.Value, length)).FirstOrDefault(s => s != null);

        return new(volume.Id, Source, info?.Title, info?.Subtitle, info?.Description,
            Isbn(10), Isbn(13), info?.PageCount > 0 ? info.PageCount : null,
            Bibliography.Date(info?.PublishedDate), info?.Language,
            info?.ImageLinks?.Thumbnail ?? info?.ImageLinks?.SmallThumbnail,
            (info?.Authors ?? []).OfType<string>().Where(a => !string.IsNullOrWhiteSpace(a))
                .Select(a => new AuthorExtractionDto(null, Source, a)).ToArray(),
            string.IsNullOrWhiteSpace(info?.Publisher) ? [] : [new(null, Source, info.Publisher)]);
    }
}
