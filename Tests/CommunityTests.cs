using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace Tests;

public sealed partial class CrudTests
{
    [Fact]
    public async Task CommunityReturnsLatestPostsWithPersonalizedCounts()
    {
        using var writer = await Login(admin: true, name: "Ana Luísa");
        using var reader = await Login(name: "Lucas");
        var authorId = await Create(writer, "authors", new { name = "Clarice Lispector" });
        var publisherId = await Create(writer, "publishers", new { name = "Editora" });
        var bookId = await Create(writer, "books", new { authorId, publisherId, title = "A Hora da Estrela" });
        var older = await Create(reader, "posts", new { bookId, content = "Primeiro" });
        var postId = await Create(writer, "posts", new { bookId, content = "Resenha", rating = 4.5 });
        var parentCommentId = await Create(reader, "comments", new { postId, content = "Olá" });
        await Create(writer, "comments", new { postId, parentCommentId, content = "Resposta" });
        var comments = await reader.GetFromJsonAsync<JsonElement[]>($"community/posts/{postId}/comments");
        Assert.Equal(2, comments!.Length);
        Assert.Equal(parentCommentId, comments.Single(c => c.GetProperty("content").GetString() == "Resposta")
            .GetProperty("parentCommentId").GetGuid());
        Assert.Empty((await reader.GetFromJsonAsync<JsonElement[]>($"community/posts/{older}/comments"))!);
        var like = $"posts/{postId}/like";
        Assert.Equal(HttpStatusCode.NoContent, (await reader.PutAsync(like, null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await reader.PutAsync(like, null)).StatusCode);

        var item = Assert.Single((await reader.GetFromJsonAsync<JsonElement[]>("community?limit=1"))!);
        Assert.Equal(postId, item.GetProperty("id").GetGuid());
        Assert.Equal("AL", item.GetProperty("user").GetProperty("initials").GetString());
        Assert.Equal("@analuisa", item.GetProperty("user").GetProperty("displayHandle").GetString());
        Assert.DoesNotContain("@example.invalid", item.GetRawText());
        Assert.Equal("Clarice Lispector", item.GetProperty("book").GetProperty("author").GetString());
        Assert.Equal(4.5m, item.GetProperty("rating").GetDecimal());
        Assert.Equal(2, item.GetProperty("commentCount").GetInt32());
        Assert.Equal(1, item.GetProperty("likeCount").GetInt32());
        Assert.True(item.GetProperty("likedByMe").GetBoolean());
        var feed = await writer.GetFromJsonAsync<JsonElement[]>("community");
        Assert.False(feed![0].GetProperty("likedByMe").GetBoolean());
        Assert.Equal(HttpStatusCode.NoContent, (await writer.DeleteAsync(like)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await writer.PutAsync(like, null)).StatusCode);
        feed = await reader.GetFromJsonAsync<JsonElement[]>("community");
        Assert.Equal(2, feed![0].GetProperty("likeCount").GetInt32());
        Assert.Equal(HttpStatusCode.NoContent, (await reader.DeleteAsync(like)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await reader.DeleteAsync(like)).StatusCode);
        feed = await reader.GetFromJsonAsync<JsonElement[]>("community");
        Assert.False(feed![0].GetProperty("likedByMe").GetBoolean());
        Assert.Equal(1, feed[0].GetProperty("likeCount").GetInt32());
        var missing = $"posts/{Guid.NewGuid()}/like";
        Assert.Equal(HttpStatusCode.NotFound, (await reader.PutAsync(missing, null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await reader.DeleteAsync(missing)).StatusCode);
        var next = Assert.Single((await reader.GetFromJsonAsync<JsonElement[]>("community?offset=1"))!);
        Assert.Equal(older, next.GetProperty("id").GetGuid());
        Assert.Equal(HttpStatusCode.BadRequest, (await reader.GetAsync("community?limit=101")).StatusCode);
    }
}
