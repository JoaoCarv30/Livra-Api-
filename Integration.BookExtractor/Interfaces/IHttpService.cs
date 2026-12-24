using Domain.Enums;

namespace Integration.BookExtractor.Interfaces;

internal interface IHttpService
{
    Task<T?> GetAsync<T>(SourceEnum source, string path, CancellationToken ct) where T : class;
}
