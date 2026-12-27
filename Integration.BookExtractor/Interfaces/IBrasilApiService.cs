using Integration.BookExtractor.Models.Common;

namespace Integration.BookExtractor.Interfaces;

public interface IBrasilApiService
{
    Task<BookExtractionDto?> GetByIsbnAsync(string isbn, CancellationToken cancellationToken = default);
}
