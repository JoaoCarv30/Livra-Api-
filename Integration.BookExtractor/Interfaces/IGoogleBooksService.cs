using Integration.BookExtractor.Models.Common;

namespace Integration.BookExtractor.Interfaces;

public interface IGoogleBooksService
{
    Task<Page<BookExtractionDto>> SearchByTitleAsync(string title, int offset = 0, int limit = 20, string? language = null, CancellationToken ct = default);
    Task<Page<BookExtractionDto>> SearchByAuthorAsync(string author, int offset = 0, int limit = 20, string? language = null, CancellationToken ct = default);
    Task<Page<BookExtractionDto>> SearchByIsbnAsync(string isbn, int offset = 0, int limit = 20, string? language = null, CancellationToken ct = default);
    Task<BookExtractionDto?> GetVolumeAsync(string volumeId, CancellationToken ct = default);
}
