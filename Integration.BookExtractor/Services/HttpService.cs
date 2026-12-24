using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Domain.Enums;
using Integration.BookExtractor.Interfaces;
using Microsoft.Extensions.Logging;

namespace Integration.BookExtractor.Services;

internal sealed class HttpService(IHttpClientFactory factory, ILogger<HttpService> logger) : IHttpService
{
    private readonly SemaphoreSlim openLibraryGate = new(1);
    private Task nextRequest = Task.CompletedTask;

    private async Task WaitForOpenLibraryAsync(CancellationToken ct)
    {
        await openLibraryGate.WaitAsync(ct);
        try
        {
            await nextRequest.WaitAsync(ct);
            nextRequest = Task.Delay(TimeSpan.FromSeconds(1));
        }
        finally
        {
            openLibraryGate.Release();
        }
    }

    public async Task<T?> GetAsync<T>(SourceEnum source, string path, CancellationToken ct) where T : class
    {
        if (source == SourceEnum.OpenLibrary)
            await WaitForOpenLibraryAsync(ct);

        using var client = factory.CreateClient(source.ToString());
        try
        {
            using var response = await client.GetAsync(path, ct);
            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                throw new RateLimitException(source, response.Headers.RetryAfter);

            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<T>(ct)
                ?? throw new JsonException("Resposta JSON nula.");
        }
        catch (OperationCanceledException ex) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning("Tempo limite excedido em {Source}", source);
            throw new TimeoutException($"Tempo limite excedido em {source}.", ex);
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Resposta inválida de {Source}", source);
            throw new InvalidDataException($"Resposta vazia ou inválida de {source}.", ex);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "Erro de comunicação com {Source} ({Status})", source, ex.StatusCode);
            throw;
        }
    }
}
