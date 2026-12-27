using Domain.Enums;
using Integration.BookExtractor.Interfaces;
using Integration.BookExtractor.Mappers;
using Integration.BookExtractor.Models.BrasilApi;
using Integration.BookExtractor.Models.Common;

namespace Integration.BookExtractor.Services;

internal sealed class BrasilApiService(IHttpService httpService) : IBrasilApiService
{
    public async Task<BookExtractionDto?> GetByIsbnAsync(string isbn, CancellationToken cancellationToken = default)
    {
        var normalizedIsbn = Bibliography.Isbn(isbn, 13) ?? Bibliography.Isbn(isbn, 10);
        if (normalizedIsbn == null)
        {
            return null;
        }

        var response = await httpService.GetAsync<BookResponse>(SourceEnum.BrasilApi,
            $"isbn/v1/{normalizedIsbn}", cancellationToken);
        if (response == null)
        {
            return null;
        }

        return BrasilApiMapper.Map(response, normalizedIsbn);
    }
}
