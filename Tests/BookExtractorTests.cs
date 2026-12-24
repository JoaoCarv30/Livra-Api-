using System.Net;
using Domain.Enums;
using Integration.BookExtractor;
using Integration.BookExtractor.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Tests;

public sealed class BookExtractorTests
{
    private sealed class Handler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            return Task.FromResult(respond(request));
        }
    }

    private static ServiceProvider Setup(Func<HttpRequestMessage, HttpResponseMessage> respond)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["BookExtractor:GoogleBooksApiKey"] = "test"
        }).Build();
        var services = new ServiceCollection().AddBookExtractor(config);
        foreach (var provider in new[] { SourceEnum.OpenLibrary, SourceEnum.GoogleBooks })
            services.AddHttpClient(provider.ToString()).ConfigurePrimaryHttpMessageHandler(() => new Handler(respond));
        return services.BuildServiceProvider();
    }

    private static HttpResponseMessage Json(string body) => new() { Content = new StringContent(body) };

    [Fact]
    public async Task EditionsKeepSeparateMetadata()
    {
        using var services = Setup(request =>
        {
            Assert.Equal("/works/OL1W/editions.json?offset=2&limit=2", request.RequestUri!.PathAndQuery);
            return Json("""
                {"size":4,"entries":[
                  {"key":"/books/OL2M","covers":[-1,123],"publish_date":"April 2, 2020",
                   "authors":[{"key":"/authors/OL7A"}],"publishers":["A","B"],
                   "languages":[{"key":"/languages/por"}],"description":{"value":"Texto"}},
                  {"key":"/books/OL3M","isbn_13":["978-0-306-40615-7"],"publish_date":"2020"}]}
                """);
        });
        var page = await services.GetRequiredService<IOpenLibraryService>().GetEditionsAsync("OL1W", 2, 2);
        Assert.Equal(4, page.Total);
        var first = page.Items[0];
        Assert.Equal("OL2M", first.SourceId);
        Assert.Equal("OL7A", Assert.Single(first.Authors).SourceId);
        Assert.Equal(2, first.Publishers.Count);
        Assert.Equal("por", first.Language);
        Assert.Equal("Texto", first.Description);
        Assert.Equal(new DateOnly(2020, 4, 2), first.PublishedDate);
        Assert.Null(first.Isbn13);
        Assert.Equal("https://covers.openlibrary.org/b/id/123-L.jpg?default=false", first.CoverImageSourceUrl);
        Assert.Null(page.Items[1].PublishedDate);
        Assert.Empty(page.Items[1].Publishers);
        Assert.Contains("/isbn/9780306406157-L.jpg", page.Items[1].CoverImageSourceUrl);
    }

    [Fact]
    public async Task GoogleSearchUsesOptionsAndPreservesAuthors()
    {
        using var services = Setup(request =>
        {
            Assert.Equal("/books/v1/volumes?q=intitle:A%20%26%20B&startIndex=3&maxResults=5&langRestrict=pt",
                request.RequestUri!.PathAndQuery);
            Assert.Equal("test", request.Headers.GetValues("X-Goog-Api-Key").Single());
            return Json("""
                {"totalItems":8,"items":[{"id":"abc","volumeInfo":{"authors":["A","B"],
                 "publisher":"P","publishedDate":"2020-05","industryIdentifiers":[
                 {"type":"ISBN_10","identifier":"0306406152"}]}}]}
                """);
        });
        var page = await services.GetRequiredService<IGoogleBooksService>().SearchByTitleAsync("A & B", 3, 5, "pt");
        var book = Assert.Single(page.Items);
        Assert.Equal(SourceEnum.GoogleBooks, book.Source);
        Assert.Equal("0306406152", book.Isbn10);
        Assert.Equal(2, book.Authors.Count);
        Assert.All(book.Authors, author => Assert.Null(author.SourceId));
        Assert.Null(Assert.Single(book.Publishers).SourceId);
        Assert.Null(book.PublishedDate);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("null")]
    public async Task InvalidBodyIsNotANotFound(string body)
    {
        using var services = Setup(_ => Json(body));
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            services.GetRequiredService<IGoogleBooksService>().GetVolumeAsync("id"));
    }

    [Fact]
    public async Task DistinguishesMissingRecordsRateLimitsAndCommunicationErrors()
    {
        using var services = Setup(request => request.RequestUri!.Segments.Last() switch
        {
            "missing" => new(HttpStatusCode.NotFound),
            "busy" => new(HttpStatusCode.TooManyRequests) { Headers = { RetryAfter = new(TimeSpan.FromSeconds(10)) } },
            "timeout" => throw new TaskCanceledException(),
            "network" => throw new HttpRequestException(),
            _ => new(HttpStatusCode.InternalServerError)
        });
        var google = services.GetRequiredService<IGoogleBooksService>();
        Assert.Null(await google.GetVolumeAsync("missing"));
        var busy = await Assert.ThrowsAsync<RateLimitException>(() => google.GetVolumeAsync("busy"));
        Assert.Equal(TimeSpan.FromSeconds(10), busy.RetryAfter?.Delta);
        var error = await Assert.ThrowsAsync<HttpRequestException>(() => google.GetVolumeAsync("error"));
        Assert.Equal(HttpStatusCode.InternalServerError, error.StatusCode);
        await Assert.ThrowsAsync<HttpRequestException>(() => google.GetVolumeAsync("network"));
        await Assert.ThrowsAsync<TimeoutException>(() => google.GetVolumeAsync("timeout"));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => google.GetVolumeAsync("id", new(true)));
    }
}
