using Domain.Enums;
using Integration.BookExtractor.Interfaces;
using Integration.BookExtractor.Options;
using Integration.BookExtractor.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Integration.BookExtractor;

public static class DependencyInjection
{
    public static IServiceCollection AddBookExtractor(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<BookExtractorOptions>().Bind(configuration.GetSection("BookExtractor"))
            .Validate(o => o.Timeout > TimeSpan.Zero, "BookExtractor:Timeout deve ser positivo.");

        services.AddHttpClient(nameof(SourceEnum.OpenLibrary), (sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<BookExtractorOptions>>().Value;
            client.BaseAddress = new Uri("https://openlibrary.org/");
            client.Timeout = options.Timeout;
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Livra/1.0");
            if (!string.IsNullOrWhiteSpace(options.OpenLibraryContact))
                client.DefaultRequestHeaders.UserAgent.ParseAdd($"({options.OpenLibraryContact})");
        });

        services.AddHttpClient(nameof(SourceEnum.GoogleBooks), (sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<BookExtractorOptions>>().Value;
            client.BaseAddress = new Uri("https://www.googleapis.com/books/v1/");
            client.Timeout = options.Timeout;
            if (!string.IsNullOrWhiteSpace(options.GoogleBooksApiKey))
                client.DefaultRequestHeaders.Add("X-Goog-Api-Key", options.GoogleBooksApiKey);
        });

        services.AddHttpClient(nameof(SourceEnum.BrasilApi), (serviceProvider, client) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<BookExtractorOptions>>().Value;
            client.BaseAddress = new Uri("https://brasilapi.com.br/api/");
            client.Timeout = options.Timeout;
        });

        services.AddScoped<IBrasilApiService, BrasilApiService>();
        services.AddSingleton<IHttpService, HttpService>();
        services.AddScoped<IOpenLibraryService, OpenLibraryService>();
        services.AddScoped<IGoogleBooksService, GoogleBooksService>();
        return services;
    }
}
