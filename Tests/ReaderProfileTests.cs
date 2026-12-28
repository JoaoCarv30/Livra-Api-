using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Application.Services;
using Xunit;

namespace Tests;

public sealed partial class CrudTests
{
    [Fact]
    public async Task ReaderProfileRespectsFriendshipAndReviewVisibility()
    {
        using var owner = await Login(admin: true, name: "Ana Reis");
        using var viewer = await Login(name: "Beto");
        var authorId = await Create(owner, "authors", new { name = "Autor" });
        var publisherId = await Create(owner, "publishers", new { name = "Editora" });
        var bookId = await Create(owner, "books", new { authorId, publisherId, title = "Livro", pageCount = 200 });
        await Create(owner, "userBooks", new { bookId, currentPage = 70, readingStatus = 1 });
        var postId = await Create(owner, "posts", new { bookId, content = "Resenha pública", rating = 4.5 });
        var post = await owner.GetFromJsonAsync<JsonElement>($"posts/{postId}");
        var id = post.GetProperty("userId").GetGuid();
        var route = $"readers/{id}/profile";
        async Task<ReaderProfileDto> Read(HttpClient client) => (await client.GetFromJsonAsync<ReaderProfileDto>(route))!;
        var profile = await Read(viewer);
        Assert.Equal("AR", profile.User.Initials);
        Assert.Equal(4.5m, profile.RecentReview!.Rating);
        Assert.Null(profile.CurrentReading);
        Assert.True(profile.Relationship.CanSend);
        Assert.DoesNotContain("@example.invalid", await viewer.GetStringAsync(route));
        var self = await Read(owner);
        Assert.True(self.Relationship.IsSelf);
        Assert.False(self.Relationship.CanSend);
        Assert.Equal(35, self.CurrentReading!.ProgressPercentage);

        await Create(owner, "bookAvaliations", new { bookId, rating = 5, comment = "Amigos", audience = "FriendsOnly" });
        var sent = await viewer.PostAsync($"friendships/requests/{id}", null);
        sent.EnsureSuccessStatusCode();
        var request = (await Read(viewer)).Relationship.SentRequestId;
        Assert.NotNull(request);
        Assert.Equal("Resenha pública", (await Read(viewer)).RecentReview!.Content);
        var sender = Assert.Single((await owner.GetFromJsonAsync<JsonElement[]>("friendships/requests/received"))!);
        var senderId = sender.GetProperty("user").GetProperty("id").GetGuid();
        var incoming = await owner.GetFromJsonAsync<ReaderProfileDto>($"readers/{senderId}/profile");
        Assert.Equal(request, incoming!.Relationship.ReceivedRequestId);
        (await owner.PatchAsync($"friendships/requests/{request}/accept", null)).EnsureSuccessStatusCode();
        profile = await Read(viewer);
        Assert.True(profile.Relationship.IsFriend);
        Assert.Equal(1, profile.FriendCount);
        Assert.Equal(35, profile.CurrentReading!.ProgressPercentage);
        Assert.Equal("Amigos", profile.RecentReview!.Content);
        (await viewer.DeleteAsync($"friendships/{id}")).EnsureSuccessStatusCode();
        Assert.Null((await Read(viewer)).CurrentReading);
        Assert.Equal("Resenha pública", (await Read(viewer)).RecentReview!.Content);
        Assert.Equal(HttpStatusCode.NotFound, (await viewer.GetAsync($"readers/{Guid.NewGuid()}/profile")).StatusCode);
    }
}
