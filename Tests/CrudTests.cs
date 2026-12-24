using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Domain.Entities;
using Domain.Enums;
using Domain.Validators;
using Infra.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Tests;

public sealed class CrudTests : IDisposable
{
    private readonly LibraryHandler library = new();
    private readonly TestHost host;

    public CrudTests() => host = new TestHost(openLibrary: library);

    private sealed class LibraryHandler : HttpMessageHandler
    {
        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Calls++;
            var json = request.RequestUri!.AbsolutePath switch
            {
                "/search.json" => """
                    {"docs":[{"key":"/works/OL1W","title":"Dom Casmurro",
                    "author_name":["Machado de Assis"],"author_key":["OL2A"]}]}
                    """,
                "/books/OL63972027M.json" => """
                    {"key":"/books/OL63972027M","works":[{"key":"/works/OL1W"}],
                    "number_of_pages":200,"languages":[{"key":"/languages/por"}],"publish_date":"194-"}
                    """,
                "/works/OL1W.json" => """
                    {"key":"/works/OL1W","description":{"value":"Descrição da obra"},"covers":[-1,647501]}
                    """,
                "/works/OL1W/editions.json" => """
                    {"entries":[
                    {"key":"/books/OL4M","languages":[{"key":"/languages/eng"}],"publishers":["B"],
                     "covers":[23],"number_of_pages":300,"isbn_13":["9780306406157"]},
                    {"key":"/books/OL5M","languages":[{"key":"/languages/por"}],"publishers":["C"]},
                    {"key":"/books/OL3M","languages":[{"key":"/languages/por"}],"title":"Dom Casmurro","publishers":["Editora A"],
                    "authors":[{"key":"/authors/OL2A"}],"number_of_pages":200}]}
                    """,
                _ => throw new InvalidOperationException()
            };
            return Task.FromResult(new HttpResponseMessage { Content = new StringContent(json) });
        }
    }

    private sealed class RejectChangesValidator<TEntity> : IValidator<TEntity>
    {
        public Task Validate(TEntity entity, Guid actor, CancellationToken cancellationToken)
        {
            Assert.NotEqual(Guid.Empty, actor);
            throw new System.ComponentModel.DataAnnotations.ValidationException(typeof(TEntity).Name);
        }
    }

    [Theory]
    [InlineData(typeof(Author))]
    [InlineData(typeof(Publisher))]
    [InlineData(typeof(Book))]
    public async Task GetByNameDoesNotPersistPartialRecordsWhenValidationFails(Type rejectedEntity)
    {
        using var validationHost = new TestHost(openLibrary: library, configureServices: services =>
        {
            services.AddScoped(typeof(IValidator<>).MakeGenericType(rejectedEntity),
                typeof(RejectChangesValidator<>).MakeGenericType(rejectedEntity));
        });
        using var client = await Login(testHost: validationHost);
        var response = await client.GetAsync("books/GetByName?name=Dom%20Casmurro");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(rejectedEntity.Name, await response.Content.ReadAsStringAsync());

        using var scope = validationHost.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<BaseContext>();
        Assert.Empty(database.Books);
        Assert.Empty(database.Authors);
        Assert.Empty(database.Publishers);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task GetByNameImportsOnceAndReusesCatalog(bool hasRelatedRecords)
    {
        using var client = await Login();
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BaseContext>();
        if (hasRelatedRecords)
        {
            db.Authors.Add(new Author { Name = "Machado de Assis" });
            db.Publishers.Add(new Publisher { Name = "Editora A" });
            await db.SaveChangesAsync();
        }
        var book = await client.GetFromJsonAsync<JsonElement>("books/GetByName?name=Dom%20Casmurro");
        var cached = await client.GetFromJsonAsync<JsonElement>("books/GetByName?name=%20dom%20casmurro%20");
        Assert.Equal(3, library.Calls);
        Assert.Equal("Descrição da obra", book.GetProperty("description").GetString());
        Assert.Contains("/id/647501-L.jpg", book.GetProperty("coverImageSourceUrl").GetString());
        Assert.Equal(JsonValueKind.Null, book.GetProperty("isbn13").ValueKind);
        Assert.Equal("OL3M", book.GetProperty("sourceId").GetString());
        Assert.Equal(book.GetProperty("id").GetGuid(), cached.GetProperty("id").GetGuid());
        var saved = Assert.Single(db.Books);
        Assert.Equal(saved.Id, book.GetProperty("id").GetGuid());
        Assert.Equal(saved.AuthorId, Assert.Single(db.Authors).Id);
        Assert.Equal(saved.PublisherId, Assert.Single(db.Publishers).Id);
    }

    [Fact]
    public async Task GetByNameValidatesExistingBookBeforeSavingMissingFields()
    {
        using var validationHost = new TestHost(openLibrary: library, configureServices: services =>
        {
            services.AddScoped<IValidator<Book>, RejectChangesValidator<Book>>();
        });
        using var client = await Login(testHost: validationHost);
        using var scope = validationHost.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<BaseContext>();
        database.Books.Add(new Book
        {
            Title = "Dom Casmurro",
            Source = SourceEnum.OpenLibrary,
            SourceId = "OL63972027M",
            Author = new Author { Name = "Machado de Assis" },
            Publisher = new Publisher { Name = "Editora A" }
        });
        await database.SaveChangesAsync();
        database.ChangeTracker.Clear();

        var response = await client.GetAsync("books/GetByName?name=Dom%20Casmurro");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var savedBook = Assert.Single(database.Books);
        Assert.Null(savedBook.Description);
        Assert.Null(savedBook.CoverImageSourceUrl);
        Assert.Null(savedBook.PageCount);
    }

    [Theory]
    [InlineData(SourceEnum.OpenLibrary)]
    [InlineData(SourceEnum.Manual)]
    public async Task GetByNameCompletesSavedBookWithoutReplacingEdition(SourceEnum source)
    {
        using var client = await Login();
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BaseContext>();
        var original = new Book
        {
            Title = "Dom Casmurro", PageCount = 404, Source = source,
            SourceId = source == SourceEnum.OpenLibrary ? "OL63972027M" : null,
            Author = new Author { Name = "Machado de Assis" },
            Publisher = new Publisher { Name = "Editora original" },
            Subtitle = "Local"
        };
        db.Books.Add(original);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var result = await client.GetFromJsonAsync<JsonElement>("books/GetByName?name=Dom%20Casmurro");
        Assert.Equal("Descrição da obra", result.GetProperty("description").GetString());
        var saved = Assert.Single(db.Books);
        Assert.Equal(original.Id, saved.Id);
        Assert.Equal(original.SourceId, saved.SourceId);
        Assert.Equal(original.AuthorId, saved.AuthorId);
        Assert.Equal(original.PublisherId, saved.PublisherId);
        Assert.Equal("Local", saved.Subtitle);
        Assert.Equal(404, saved.PageCount);
        Assert.Equal("Descrição da obra", saved.Description);
        Assert.Equal("https://covers.openlibrary.org/b/id/647501-L.jpg?default=false", saved.CoverImageSourceUrl);
        Assert.Equal(source == SourceEnum.OpenLibrary ? "por" : null, saved.Language);
        Assert.Null(saved.PublishedDate);
        Assert.Equal(2, library.Calls);
    }

    [Fact]
    public async Task GetByNameRejectsBlankAndUnrelatedResults()
    {
        using var client = await Login();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("books/GetByName?name=%20")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("books/GetByName?name=Outro")).StatusCode);
        Assert.Equal(1, library.Calls);
    }

    public void Dispose() => host.Dispose();

    private async Task<HttpClient> Login(bool admin = false, TestHost? testHost = null)
    {
        testHost ??= host;
        using var scope = testHost.Services.CreateScope();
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
        var client = testHost.CreateClient(new() { BaseAddress = new Uri("https://localhost/api/") });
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
