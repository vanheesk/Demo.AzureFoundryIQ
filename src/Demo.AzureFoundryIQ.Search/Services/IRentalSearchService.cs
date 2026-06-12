using Demo.AzureFoundryIQ.Contracts.Api;
using Demo.AzureFoundryIQ.Search.Models;

namespace Demo.AzureFoundryIQ.Search.Services;

public interface IRentalSearchService
{
    Task<SearchResponse> SearchAsync(string? term, bool includePii, CancellationToken cancellationToken);
    Task IndexRentalAsync(RentalHouseDocument document, CancellationToken cancellationToken);
    Task DeleteRentalAsync(Guid rentalId, CancellationToken cancellationToken);
    Task FullReindexAsync(IReadOnlyCollection<RentalHouseDocument> documents, CancellationToken cancellationToken);
}
