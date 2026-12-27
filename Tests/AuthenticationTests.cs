using System.Net;
using System.Net.Http.Json;
using Domain.Entities;
using Infra.CrossCutting.Models.Authentications;
using Infra.Data;
using Integration.EmailSender;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace Tests;

public sealed class TestHost(string environment = "Testing", HttpMessageHandler? openLibrary = null,
    Action<IServiceCollection>? configureServices = null) : WebApplicationFactory<Program>, IEmailSender
{
    public string Code { get; private set; } = "";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environment);
        var database = Guid.NewGuid().ToString();
        builder.ConfigureServices(services =>
        {
            if (openLibrary != null)
            {
                foreach (var provider in new[] { "OpenLibrary", "GoogleBooks", "BrasilApi" })
                {
                    services.AddHttpClient(provider).ConfigurePrimaryHttpMessageHandler(() => openLibrary);
                }
            }
            services.RemoveAll<IDbContextOptionsConfiguration<BaseContext>>();
            services.AddDbContext<BaseContext>(o => o.UseInMemoryDatabase(database));
            services.AddSingleton<IEmailSender>(this);
            configureServices?.Invoke(services);
        });
    }

    public Task SendEmailAsync(string email, string subject, string html, CancellationToken token = default)
    {
        Code = html.Split("<pre>")[1].Split("</pre>")[0];
        return Task.CompletedTask;
    }
}

public class AuthenticationTests : IDisposable
{
    private const string Email = "teste@example.invalid";
    private readonly string password = Guid.NewGuid() + "!Aa1";
    private readonly TestHost host = new();
    private readonly HttpClient client;
    private HttpClient NewClient() => host.CreateClient(new() { BaseAddress = new Uri("https://localhost/api/authentication/") });

    public AuthenticationTests() => client = NewClient();
    public void Dispose() => host.Dispose();

    private async Task<HttpResponseMessage> Post(string path, object body, HttpClient? browser = null)
    {
        browser ??= client;
        var csrf = await browser.GetFromJsonAsync<Dictionary<string, string>>("csrf");
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", csrf!["token"]);
        return await browser.SendAsync(request);
    }

    [Fact]
    public async Task DevelopmentAllowsLoginWithoutSendingEmail()
    {
        using var local = new TestHost("Development");
        using var browser = local.CreateClient(new() { BaseAddress = new Uri("https://localhost/api/authentication/") });
        var registration = await Post("register", new RegisterDto(Email, password), browser);
        Assert.Equal(HttpStatusCode.Accepted, registration.StatusCode);
        Assert.Empty(local.Code);
        (await Post("login", new LoginDto(Email, password), browser)).EnsureSuccessStatusCode();
        (await browser.GetAsync("me")).EnsureSuccessStatusCode();
    }

    private async Task Register()
    {
        (await Post("register", new RegisterDto(Email, password))).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, (await Post("login", new LoginDto(Email, password))).StatusCode);
        (await Post("confirm", new ConfirmDto(Email, host.Code))).EnsureSuccessStatusCode();
        (await Post("login", new LoginDto(Email, password))).EnsureSuccessStatusCode();
        (await client.GetAsync("me")).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task RegistrationAssignsRequiredFreeAccountType()
    {
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BaseContext>();
        Assert.True(db.Database.IsInMemory());
        await db.Database.EnsureCreatedAsync();

        (await Post("register", new { Email, Password = password, AccountTypeId = Guid.NewGuid() }))
            .EnsureSuccessStatusCode();

        var user = await db.Users.AsNoTracking().Include(x => x.AccountType).SingleAsync();
        Assert.Equal(AccountType.FreeId, user.AccountTypeId);
        Assert.Equal("Gratuito", user.AccountType.Name);
        Assert.True(db.Model.FindEntityType(typeof(User))!
            .FindNavigation(nameof(User.AccountType))!.ForeignKey.IsRequired);
    }

    [Fact]
    public async Task RejectsAnonymousSessionAndMissingCsrf()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("me")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("login", new LoginDto(Email, password))).StatusCode);
    }

    [Fact]
    public async Task ChangeRevokesOtherSessionAndLogoutClearsCookie()
    {
        await Register();
        using var other = NewClient();
        (await Post("login", new LoginDto(Email, password), other)).EnsureSuccessStatusCode();
        (await other.GetAsync("me")).EnsureSuccessStatusCode();
        (await Post("changePassword", new ChangePasswordDto(password, password + "x"))).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, (await other.GetAsync("me")).StatusCode);
        (await Post("logout", new { })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("me")).StatusCode);
    }

    [Fact]
    public async Task ResetInvalidatesOldPassword()
    {
        await Register();
        (await Post("logout", new { })).EnsureSuccessStatusCode();
        (await Post("forgotPassword", new EmailDto(Email))).EnsureSuccessStatusCode();
        (await Post("resetPassword", new ResetPasswordDto(Email, host.Code, password + "x"))).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, (await Post("login", new LoginDto(Email, password))).StatusCode);
        (await Post("login", new LoginDto(Email, password + "x"))).EnsureSuccessStatusCode();
    }

    // RFC 6238, como em um aplicativo autenticador externo.
    private static string AuthenticatorCode(string key)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var bits = string.Concat(key.Select(c => Convert.ToString(alphabet.IndexOf(c), 2).PadLeft(5, '0')));
        var bytes = Enumerable.Range(0, bits.Length / 8)
            .Select(i => Convert.ToByte(bits.Substring(i * 8, 8), 2)).ToArray();
        Span<byte> counter = stackalloc byte[8];
        System.Buffers.Binary.BinaryPrimitives.WriteInt64BigEndian(counter, DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30);
        var hash = System.Security.Cryptography.HMACSHA1.HashData(bytes, counter);
        var number = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(hash.AsSpan(hash[^1] & 15));
        return ((number & int.MaxValue) % 1000000).ToString("D6");
    }

    [Fact]
    public async Task TwoFactorRequiresSecondStepAndRecoveryIsSingleUse()
    {
        await Register();
        (await Post("setup", new { })).EnsureSuccessStatusCode();
        using var scope = host.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var user = (await users.FindByEmailAsync(Email))!;
        var code = AuthenticatorCode((await users.GetAuthenticatorKeyAsync(user))!);
        var response = await Post("enable", new CodeDto(code));
        var codes = await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<string[]>();
        (await Post("logout", new { })).EnsureSuccessStatusCode();
        var login = await Post("login", new LoginDto(Email, password));
        Assert.True((await login.Content.ReadFromJsonAsync<AuthenticationDto>())!.Is2FactorRequired);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("me")).StatusCode);
        (await Post("login", new LoginDto(Email, password, TwoFactorCode: code))).EnsureSuccessStatusCode();
        (await Post("logout", new { })).EnsureSuccessStatusCode();
        var recovery = new LoginDto(Email, password, TwoFactorRecoveryCode: codes![0]);
        (await Post("login", recovery)).EnsureSuccessStatusCode();
        (await Post("logout", new { })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, (await Post("login", recovery)).StatusCode);
    }
}
