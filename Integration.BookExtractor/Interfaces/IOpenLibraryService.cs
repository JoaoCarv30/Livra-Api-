using Integration.BookExtractor.Models.Common;

namespace Integration.BookExtractor.Interfaces;

public interface IOpenLibraryService
{
    Task<Page<WorkExtractionDto>> SearchByTitleAsync(string title, int offset = 0, int limit = 20, CancellationToken cancellationToken = default);
    Task<Page<WorkExtractionDto>> SearchByAuthorAsync(string author, int offset = 0, int limit = 20, CancellationToken cancellationToken = default);
    Task<WorkExtractionDto?> GetWorkAsync(string workId, CancellationToken cancellationToken = default);
    Task<Page<BookExtractionDto>> GetEditionsAsync(string workId, int offset = 0, int limit = 20, CancellationToken cancellationToken = default);
    Task<BookExtractionDto?> GetEditionAsync(string editionId, CancellationToken cancellationToken = default);
    Task<AuthorExtractionDto?> GetAuthorAsync(string authorId, CancellationToken cancellationToken = default);
    Task<BookExtractionDto?> GetByIsbnAsync(string isbn, CancellationToken cancellationToken = default);
}
