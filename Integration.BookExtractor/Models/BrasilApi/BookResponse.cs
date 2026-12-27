using System.Text.Json.Serialization;

namespace Integration.BookExtractor.Models.BrasilApi;

internal sealed record BookResponse(
    string? Isbn,
    string? Title,
    string? Subtitle,
    string? Synopsis,
    string?[]? Authors,
    string? Publisher,
    [property: JsonPropertyName("page_count")] int? PageCount,
    [property: JsonPropertyName("cover_url")] string? CoverUrl);
