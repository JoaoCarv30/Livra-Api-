using System.Net;
using System.Net.Http.Headers;
using Domain.Enums;

namespace Integration.BookExtractor;

public sealed class RateLimitException(SourceEnum source, RetryConditionHeaderValue? retryAfter)
    : HttpRequestException($"Limite de consultas de {source} atingido.", null, HttpStatusCode.TooManyRequests)
{
    public RetryConditionHeaderValue? RetryAfter { get; } = retryAfter;
}
