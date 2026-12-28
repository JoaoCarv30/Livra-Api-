using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace Tests;

public sealed partial class CrudTests
{
    [Fact]
    public async Task RequestsRespectDirectionAndPreventDuplicates()
    {
        using var ana = await Login(name: "Ana");
        using var joao = await Login(name: "João");
        var result = Assert.Single((await ana.GetFromJsonAsync<JsonElement[]>("users/search?term=joão"))!);
        Assert.False(result.TryGetProperty("email", out _));
        var receiver = result.GetProperty("id").GetGuid();
        const string requests = "friendships/requests";
        var send = $"{requests}/{receiver}";
        Assert.Equal(HttpStatusCode.BadRequest, (await joao.PostAsync(send, null)).StatusCode);
        (await ana.PostAsync(send, null)).EnsureSuccessStatusCode();
        var incoming = Assert.Single((await joao.GetFromJsonAsync<JsonElement[]>($"{requests}/received"))!);
        var requester = incoming.GetProperty("user").GetProperty("id").GetGuid();
        var reverse = $"{requests}/{requester}";
        Assert.Equal(HttpStatusCode.Conflict, (await joao.PostAsync(reverse, null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await ana.PostAsync(send, null)).StatusCode);
        var path = $"{requests}/{incoming.GetProperty("id").GetGuid()}";
        (await joao.PatchAsync($"{path}/decline", null)).EnsureSuccessStatusCode();
        Assert.Empty((await ana.GetFromJsonAsync<JsonElement[]>($"{requests}/sent"))!);
        Assert.Equal(HttpStatusCode.Conflict, (await ana.PostAsync(send, null)).StatusCode);
        (await joao.PostAsync(reverse, null)).EnsureSuccessStatusCode();
        var sent = Assert.Single((await joao.GetFromJsonAsync<JsonElement[]>($"{requests}/sent"))!);
        (await joao.DeleteAsync($"{requests}/{sent.GetProperty("id").GetGuid()}")).EnsureSuccessStatusCode();
        Assert.Empty((await ana.GetFromJsonAsync<JsonElement[]>($"{requests}/received"))!);
    }
}
