using Demo.AzureFoundryIQ.Contracts.Messages;
using Demo.AzureFoundryIQ.Infrastructure.Persistence;
using Demo.AzureFoundryIQ.Search.Services;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Demo.AzureFoundryIQ.SyncWorker.Consumers;

public sealed class FullSyncRequestedConsumer(
    RentalDbContext dbContext,
    IRentalSearchService searchService) : IConsumer<FullSyncRequested>
{
    public async Task Consume(ConsumeContext<FullSyncRequested> context)
    {
        var rentals = await dbContext.RentalHouses
            .Include(x => x.Occupancies)
            .ThenInclude(x => x.Occupants)
            .AsNoTracking()
            .ToListAsync(context.CancellationToken);

        var documents = rentals.Select(x => x.ToDocument()).ToList();
        await searchService.FullReindexAsync(documents, context.CancellationToken);
    }
}
