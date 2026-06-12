using Demo.AzureFoundryIQ.Contracts.Messages;
using Demo.AzureFoundryIQ.Search.Services;
using Demo.AzureFoundryIQ.SyncWorker.Consumers;
using MassTransit;
using NSubstitute;

namespace Demo.AzureFoundryIQ.UnitTests;

public sealed class RentalDeletedConsumerTests
{
    [Fact]
    public async Task Consume_DeletesDocumentFromSearchIndex()
    {
        var searchService = Substitute.For<IRentalSearchService>();
        var consumer = new RentalDeletedConsumer(searchService);
        var context = Substitute.For<ConsumeContext<RentalDeleted>>();
        context.Message.Returns(new RentalDeleted(Guid.Parse("18ad90eb-f86e-490f-a8cf-a0674fddfd9b")));
        context.CancellationToken.Returns(CancellationToken.None);

        await consumer.Consume(context);

        await searchService.Received(1).DeleteRentalAsync(context.Message.RentalHouseId, CancellationToken.None);
    }
}
