namespace Integration.BookExtractor.Models.GoogleBooks;

internal sealed record SearchResponse(int? TotalItems, Volume?[]? Items);
internal sealed record Volume(string? Id, VolumeInfo? VolumeInfo);
internal sealed record Identifier(string? Type)
{
    [System.Text.Json.Serialization.JsonPropertyName("identifier")]
    public string? Value { get; init; }
}
internal sealed record Images(string? Thumbnail, string? SmallThumbnail);
internal sealed record VolumeInfo(
    string? Title, string? Subtitle, string? Description, string?[]? Authors,
    string? Publisher, string? PublishedDate, Identifier?[]? IndustryIdentifiers,
    int? PageCount, string? Language, Images? ImageLinks);
