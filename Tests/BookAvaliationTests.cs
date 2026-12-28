using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace Tests;

public sealed partial class CrudTests
{
    [Theory]
    [InlineData("Public", true)]
    [InlineData("FriendsOnly", false)]
    [InlineData("Private", false)]
    public async Task BookAvaliationUsesAuthenticatedAuthorAndRespectsAudience(string audience, bool visible)
    {
        using var owner = await Login(admin: true);
        using var otherReader = await Login();
        var authorId = await Create(owner, "authors", new { name = "Autor" });
        var publisherId = await Create(owner, "publishers", new { name = "Editora" });
        var bookId = await Create(owner, "books", new { authorId, publisherId, title = "Livro" });
        var spoofedId = Guid.NewGuid();
        var reviewId = await Create(owner, "bookAvaliations", new
        {
            bookId, userId = spoofedId, rating = 0, comment = "Final do livro", hasSpoiler = true, audience
        });
        var route = $"bookAvaliations/{reviewId}";
        var created = await owner.GetFromJsonAsync<JsonElement>(route);

        Assert.NotEqual(spoofedId, created.GetProperty("userId").GetGuid());
        Assert.True(created.GetProperty("hasSpoiler").GetBoolean());
        Assert.Equal(audience, created.GetProperty("audience").GetString());
        Assert.Equal(visible ? HttpStatusCode.OK : HttpStatusCode.NotFound,
            (await otherReader.GetAsync(route)).StatusCode);

        var list = await otherReader.GetFromJsonAsync<JsonElement[]>("bookAvaliations");
        Assert.Equal(visible ? 1 : 0, list!.Length);

        var details = await otherReader.GetFromJsonAsync<JsonElement>($"books/{bookId}/details");
        Assert.Equal(visible ? 1 : 0, details.GetProperty("reviews").GetArrayLength());

        var ownerDetails = await owner.GetFromJsonAsync<JsonElement>($"books/{bookId}/details");
        var review = Assert.Single(ownerDetails.GetProperty("reviews").EnumerateArray());
        Assert.Equal("Final do livro", review.GetProperty("comment").GetString());
        Assert.True(review.GetProperty("hasSpoiler").GetBoolean());
        Assert.Equal(audience, review.GetProperty("audience").GetString());
    }
}
