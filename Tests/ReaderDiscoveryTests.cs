using System.Net;
using System.Net.Http.Json;
using Domain.Entities;
using Domain.Enums;
using Domain.Repositories;
using Domain.Services;
using Infra.Data.Repositories;
using Infra.Data;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Tests;

public sealed partial class CrudTests
{
    [Fact]
    public async Task DiscoverRanksActivityExcludesFriendsAndReportsPendingRequests()
    {
        using var client = await Login(name: "Leitor");
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BaseContext>();
        var actor = db.Users.Single(u => u.Name == "Leitor");
        User Reader(string name) => db.Users.Add(new User { Id = Guid.NewGuid(), Name = name, Email = $"{name}@example.invalid" }).Entity;
        var friend = Reader("Amiga");
        var other = Reader("Outro");
        var active = Reader("João");
        active.LastName = "Silva";
        var writer = Reader("Zena");
        var commenter = Reader("Yara");
        var quiet = Reader("Ana");
        active.UserStreak = new UserStreak { CurrentStreak = 4, LongestStreak = 4 };
        db.Posts.Add(new Post { User = writer, Content = "Post" });
        db.Comments.Add(new Comment { User = commenter, Content = "Resposta" });
        Friendship Connect(User a, User b, FriendshipStatus status = FriendshipStatus.Accepted) =>
            db.Friendships.Add(new Friendship { Requester = a, Receiver = b, Status = status,
                AcceptedAt = status == FriendshipStatus.Accepted ? DateTime.UtcNow : null }).Entity;
        Connect(actor, friend);
        Connect(other, actor);
        Connect(friend, active);
        Connect(active, other);
        var sent = Connect(actor, writer, FriendshipStatus.Pending);
        var received = Connect(commenter, actor, FriendshipStatus.Pending);
        await db.SaveChangesAsync();

        const string route = "friendships/discover";
        var page = await client.GetFromJsonAsync<ReaderPage>(route);
        Assert.Equal(4, page!.Total);
        Assert.Equal(new[] { active.Id, commenter.Id, writer.Id, quiet.Id }, page.Items.Select(u => u.Id));
        Assert.Equal(2, page.Items[0].MutualFriendCount);
        Assert.True(page.Items[0].CanSend);
        Assert.Equal(received.Id, page.Items[1].ReceivedRequestId);
        Assert.Equal(sent.Id, page.Items[2].SentRequestId);
        Assert.False(page.Items[2].CanSend);
        var filtered = await client.GetFromJsonAsync<ReaderPage>(route + "?term=@joaosilva");
        Assert.Equal(active.Id, Assert.Single(filtered!.Items).Id);
        var second = await client.GetFromJsonAsync<ReaderPage>(route + "?offset=2&limit=1");
        Assert.Equal(4, second!.Total);
        Assert.Equal(writer.Id, Assert.Single(second.Items).Id);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(route + "?limit=101")).StatusCode);

        (await client.PatchAsync($"friendships/requests/{received.Id}/accept", null)).EnsureSuccessStatusCode();
        Assert.Empty((await client.GetFromJsonAsync<ReaderPage>(route + "?term=Yara"))!.Items);
    }

    [Theory]
    [InlineData(23, false)]
    [InlineData(24, true)]
    public async Task DiscoveryAndSendShareTheSameRetryWindow(int hours, bool allowed)
    {
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BaseContext>();
        var actor = new User { Id = Guid.NewGuid(), Email = "actor@example.invalid" };
        var other = new User { Id = Guid.NewGuid(), Email = "other@example.invalid" };
        var declined = new Friendship { Requester = actor, Receiver = other, Status = FriendshipStatus.Declined };
        db.Friendships.Add(declined);
        await db.SaveChangesAsync();
        var clock = new FixedClock(new DateTimeOffset(declined.UpdatedAt).AddHours(hours));
        var service = new FriendshipService(new FriendshipRepository(db), new Repository<User>(db), clock);

        var page = await service.Discover(actor.Id, null, 0, 20, default);
        Assert.Equal(allowed, Assert.Single(page.Items).CanSend);
        if (allowed)
            Assert.Equal(declined.Id, await service.Send(actor.Id, other.Id, default));
        else
            await Assert.ThrowsAsync<ConflictException>(() => service.Send(actor.Id, other.Id, default));
    }
}
