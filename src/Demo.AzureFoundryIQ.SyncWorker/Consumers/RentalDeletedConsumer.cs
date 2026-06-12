using Demo.AzureFoundryIQ.Contracts.Messages;
using Demo.AzureFoundryIQ.Search.Services;
using MassTransit;

namespace Demo.AzureFoundryIQ.SyncWorker.Consumers;

public sealed class RentalDeletedConsumer(IRentalSearchService searchService) : IConsumer<RentalDeleted>
{
    public async Task Consume(ConsumeContext<RentalDeleted> context) =>
        await searchService.DeleteRentalAsync(context.Message.RentalHouseId, context.CancellationToken);
}
