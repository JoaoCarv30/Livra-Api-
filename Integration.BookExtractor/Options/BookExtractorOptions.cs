namespace Integration.BookExtractor.Options;

public sealed class BookExtractorOptions
{
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(15);
    public string? OpenLibraryContact { get; set; }
    public bool AllowGoogleBooksPersistence { get; set; }
    public string? GoogleBooksApiKey { get; set; }
}
