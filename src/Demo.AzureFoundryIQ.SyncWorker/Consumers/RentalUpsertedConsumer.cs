using Demo.AzureFoundryIQ.Contracts.Messages;
using Demo.AzureFoundryIQ.Infrastructure.Persistence;
using Demo.AzureFoundryIQ.Search.Services;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Demo.AzureFoundryIQ.SyncWorker.Consumers;

public sealed class RentalUpsertedConsumer(
    RentalDbContext dbContext,
    IRentalSearchService searchService) : IConsumer<RentalUpserted>
{
    public async Task Consume(ConsumeContext<RentalUpserted> context)
    {
        var rental = await dbContext.RentalHouses
            .Include(x => x.Occupancies)
            .ThenInclude(x => x.Occupants)
            .FirstOrDefaultAsync(x => x.Id == context.Message.RentalHouseId, context.CancellationToken);

        if (rental is null)
        {
            return;
        }

        await searchService.IndexRentalAsync(rental.ToDocument(), context.CancellationToken);
    }
}
