using Domain.Enums;

namespace Integration.BookExtractor.Models.Common;

public sealed record Page<T>(IReadOnlyList<T> Items, int? Total, int Offset, int Limit);

public sealed record AuthorExtractionDto(string? SourceId, SourceEnum Source, string? Name, string? Biography = null);
public sealed record PublisherExtractionDto(string? SourceId, SourceEnum Source, string Name);

public sealed record WorkExtractionDto(string SourceId, SourceEnum Source, string? Title,
    string? Description, IReadOnlyList<AuthorExtractionDto> Authors, string? CoverImageSourceUrl = null);

public sealed record BookExtractionDto(
    string SourceId,
    SourceEnum Source,
    string? Title,
    string? Subtitle,
    string? Description,
    string? Isbn10,
    string? Isbn13,
    int? PageCount,
    DateOnly? PublishedDate,
    string? Language,
    string? CoverImageSourceUrl,
    IReadOnlyList<AuthorExtractionDto> Authors,
    IReadOnlyList<PublisherExtractionDto> Publishers,
    string? WorkId = null);
