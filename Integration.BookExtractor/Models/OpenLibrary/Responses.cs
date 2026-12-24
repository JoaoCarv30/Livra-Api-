using System.Text.Json;
using System.Text.Json.Serialization;

namespace Integration.BookExtractor.Models.OpenLibrary;

internal sealed record SearchResponse(int? NumFound, Work?[]? Docs);
internal sealed record EditionsResponse(int? Size, Edition?[]? Entries);
internal sealed record Reference(string? Key, Reference? Author, string? Name);
internal sealed record Author(string? Key, string? Name, JsonElement Bio);
internal sealed record Work(string? Key, string? Title, JsonElement Description, int?[]? Covers, Reference?[]? Authors,
    [property: JsonPropertyName("author_name")] string?[]? AuthorNames,
    [property: JsonPropertyName("author_key")] string?[]? AuthorKeys);

internal sealed record Edition(
    string? Key, string? Title, string? Subtitle, JsonElement Description,
    Reference?[]? Authors, Reference?[]? Works, string?[]? Publishers, Reference?[]? Languages, int?[]? Covers,
    [property: JsonPropertyName("isbn_10")] string?[]? Isbn10,
    [property: JsonPropertyName("isbn_13")] string?[]? Isbn13,
    [property: JsonPropertyName("number_of_pages")] int? Pages,
    [property: JsonPropertyName("publish_date")] string? Date);
