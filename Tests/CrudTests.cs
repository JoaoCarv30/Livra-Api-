using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Domain.Entities;
using Infra.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Tests;

public sealed class CrudTests : IDisposable
{
    private readonly TestHost host = new();
    public void Dispose() => host.Dispose();

    private async Task<HttpClient> Login(bool admin = false)
    {
        using var scope = host.Services.CreateScope();
        var services = scope.ServiceProvider;
        await services.GetRequiredService<BaseContext>().Database.EnsureCreatedAsync();
        var users = services.GetRequiredService<UserManager<User>>();
        var email = $"{Guid.NewGuid()}@example.invalid";
        var password = Guid.NewGuid() + "!Aa1";
        var user = new User { Id = Guid.NewGuid(), Email = email, UserName = email, EmailConfirmed = true };
        Assert.True((await users.CreateAsync(user, password)).Succeeded);
        if (admin)
        {
            var roles = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
            Assert.True((await roles.CreateAsync(new("Admin"))).Succeeded);
            Assert.True((await users.AddToRoleAsync(user, "Admin")).Succeeded);
        }
        var client = host.CreateClient(new() { BaseAddress = new Uri("https://localhost/api/") });
        await SetToken(client);
        (await client.PostAsJsonAsync("authentication/login", new { email, password })).EnsureSuccessStatusCode();
        await SetToken(client);
        return client;
    }

    private static async Task SetToken(HttpClient client)
    {
        var csrf = await client.GetFromJsonAsync<Dictionary<string, string>>("authentication/csrf");
        client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", csrf!["token"]);
    }

    private static async Task<Guid> Create(HttpClient client, string route, object input)
    {
        var response = await client.PostAsJsonAsync(route, input);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = body.GetProperty("id").GetGuid();
        Assert.Equal(new Uri(client.BaseAddress!, $"{route}/{id}").AbsolutePath.ToLowerInvariant(),
            response.Headers.Location!.AbsolutePath.ToLowerInvariant());
        return id;
    }

    [Fact]
    public async Task AllResourcesSupportCrud()
    {
        using var client = await Login(true);
        var paths = new Stack<string>();
        async Task<Guid> Exercise(string route, object input, object? update = null)
        {
            var id = await Create(client, route, input);
            var path = $"{route}/{id}";
            paths.Push(path);
            Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsJsonAsync(path, update ?? input)).StatusCode);
            var item = await client.GetFromJsonAsync<JsonElement>(path);
            Assert.Equal(id, item.GetProperty("id").GetGuid());
            var list = await client.GetFromJsonAsync<JsonElement[]>(route);
            Assert.Contains(list!, x => x.GetProperty("id").GetGuid() == id);
            if (route == "users")
            {
                Assert.False(item.TryGetProperty("passwordHash", out _));
                Assert.False(item.TryGetProperty("securityStamp", out _));
                Assert.Equal("Atualizado", item.GetProperty("name").GetString());
            }
            return id;
        }

        var accountTypeId = await Exercise("accountTypes", new { name = "Premium" });
        await Exercise("users", new { email = "novo@example.invalid", password = Guid.NewGuid() + "!Aa1" },
            new { name = "Atualizado", accountTypeId });
        var authorId = await Exercise("authors", new { name = "Lima Barreto" });
        var publisherId = await Exercise("publishers", new { name = "Editora" });
        var bookId = await Exercise("books", new { title = "Clara dos Anjos", authorId, publisherId, pageCount = 120 });
        var userBookId = await Exercise("userBooks", new { bookId, currentPage = 10, readingStatus = 1 });
        await Exercise("readingSessions", new { userBookId, startedAt = DateTime.UtcNow, startPage = 1, endPage = 10 });
        var postId = await Exercise("posts", new { bookId, content = "Resenha", rating = 4 });
        await Exercise("comments", new { postId, content = "Comentário" });

        foreach (var path in paths)
        {
            Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(path)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(path)).StatusCode);
        }
    }

    [Fact]
    public async Task ValidatesReferencesRangesAndOwnership()
    {
        using var admin = await Login(true);
        using var reader = await Login();
        var authorId = await Create(admin, "authors", new { name = "Autor" });
        var publisherId = await Create(admin, "publishers", new { name = "Editora" });
        var bookId = await Create(admin, "books", new { title = "Livro", authorId, publisherId, pageCount = 10 });
        var userBookId = await Create(reader, "userBooks", new { bookId });
        var postId = await Create(reader, "posts", new { bookId, content = "Post" });
        var commentId = await Create(reader, "comments", new { postId, content = "Olá" });
        var session = new { userBookId, startedAt = DateTime.UtcNow, endPage = 8 };
        var sessionId = await Create(reader, "readingSessions", session);

        Assert.Equal(HttpStatusCode.Forbidden, (await reader.GetAsync("users")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await reader.DeleteAsync($"authors/{authorId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await reader.PostAsJsonAsync("books", new { title = "X" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"userBooks/{userBookId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"readingSessions/{sessionId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.DeleteAsync($"posts/{postId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.DeleteAsync($"comments/{commentId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await reader.PostAsJsonAsync("userBooks", new { bookId })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.DeleteAsync($"accountTypes/{AccountType.FreeId}")).StatusCode);

        var shorter = new { title = "Livro", authorId, publisherId, pageCount = 5 };
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync($"books/{bookId}", shorter)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await reader.PutAsJsonAsync($"books/{bookId}", shorter)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PutAsJsonAsync($"posts/{postId}",
            new { bookId, content = "Outro" })).StatusCode);

        async Task Invalid(HttpClient client, string path, object body) =>
            Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(path, body)).StatusCode);

        await Invalid(admin, "readingSessions", session);
        await Invalid(admin, "authors", new { name = "  " });
        await Invalid(admin, "publishers", new { name = "Teste", cnpj = "123" });
        await Invalid(admin, "books", new { title = "X", authorId = Guid.NewGuid(), publisherId });
        await Invalid(reader, "posts", new { bookId, content = "X", rating = 6 });
        await Invalid(reader, "comments", new { postId, parentCommentId = Guid.NewGuid(), content = "X" });
        await Invalid(reader, "userBooks", new { bookId, currentPage = 11 });
        await Invalid(reader, "readingSessions", new { userBookId, session.startedAt, startPage = 3, endPage = 1 });
        Assert.Equal(HttpStatusCode.BadRequest, (await reader.GetAsync("books?limit=101")).StatusCode);
    }
}
