using Azure;
using Azure.Search.Documents;
using Azure.Search.Documents.Indexes;
using Azure.Search.Documents.Indexes.Models;
using Azure.Search.Documents.Models;
using Demo.AzureFoundryIQ.Contracts.Api;
using Demo.AzureFoundryIQ.Search.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Demo.AzureFoundryIQ.Search.Services;

public sealed class RentalSearchService(
    SearchIndexClient indexClient,
    SearchOptionsBuilder optionsBuilder,
    IOptions<AzureSearchOptions> options,
    ILogger<RentalSearchService> logger) : IRentalSearchService
{
    private const int UploadBatchSize = 1000;
    private readonly AzureSearchOptions _options = options.Value;

    private string BlueIndexName => $"{_options.IndexPrefix}-blue";
    private string GreenIndexName => $"{_options.IndexPrefix}-green";

    public async Task<SearchResponse> SearchAsync(string? term, bool includePii, CancellationToken cancellationToken)
    {
        var query = optionsBuilder.Build(term, includePii);
        logger.LogInformation("Azure AI Search query: {QueryJson}", query.QueryJson);

        var searchClient = indexClient.GetSearchClient(_options.ActiveAlias);

        try
        {
            var response = await searchClient.SearchAsync<RentalHouseDocument>(query.SearchText, query.Options, cancellationToken);

            var results = new List<RentalHouseDto>();
            await foreach (var result in response.Value.GetResultsAsync())
            {
                results.Add(result.Document.ToDto());
            }

            return new SearchResponse(results, query.QueryJson);
        }
        catch (RequestFailedException ex) when (ex.Status is 404)
        {
            logger.LogWarning(
                "Search alias '{Alias}' does not exist yet; returning empty results until the sync worker has built the index.",
                _options.ActiveAlias);
            return new SearchResponse([], query.QueryJson);
        }
    }

    public async Task IndexRentalAsync(RentalHouseDocument document, CancellationToken cancellationToken)
    {
        await EnsureActiveAliasExistsAsync(cancellationToken);

        var searchClient = indexClient.GetSearchClient(_options.ActiveAlias);
        await searchClient.MergeOrUploadDocumentsAsync([document], cancellationToken: cancellationToken);
    }

    public async Task DeleteRentalAsync(Guid rentalId, CancellationToken cancellationToken)
    {
        await EnsureActiveAliasExistsAsync(cancellationToken);

        var searchClient = indexClient.GetSearchClient(_options.ActiveAlias);
        try
        {
            await searchClient.DeleteDocumentsAsync("id", [rentalId.ToString()], cancellationToken: cancellationToken);
        }
        catch (RequestFailedException ex) when (ex.Status is 404)
        {
            // Document or index already absent; nothing to delete.
        }
    }

    public async Task FullReindexAsync(IReadOnlyCollection<RentalHouseDocument> documents, CancellationToken cancellationToken)
    {
        var activeIndex = await GetActiveIndexAsync(cancellationToken);

        // Build into the inactive (standby) color while the active color keeps serving search traffic.
        var targetIndex = activeIndex == BlueIndexName ? GreenIndexName : BlueIndexName;
        await RecreateIndexAsync(targetIndex, cancellationToken);
        await UploadDocumentsAsync(targetIndex, documents, cancellationToken);

        // Flip the alias over to the freshly built color in a single atomic action.
        await SwapAliasAsync(targetIndex, cancellationToken);

        // Keep both blue/green slots present so a standby index is always available for the next swap.
        var standbyIndex = targetIndex == BlueIndexName ? GreenIndexName : BlueIndexName;
        await EnsureIndexExistsAsync(standbyIndex, cancellationToken);
    }

    private async Task EnsureActiveAliasExistsAsync(CancellationToken cancellationToken)
    {
        var activeIndex = await GetActiveIndexAsync(cancellationToken);
        if (activeIndex is not null)
        {
            return;
        }

        await FullReindexAsync([], cancellationToken);
    }

    private async Task RecreateIndexAsync(string indexName, CancellationToken cancellationToken)
    {
        await DeleteIndexIfExistsAsync(indexName, cancellationToken);
        await indexClient.CreateOrUpdateIndexAsync(IndexSchemaFactory.Create(indexName), cancellationToken: cancellationToken);
    }

    private async Task EnsureIndexExistsAsync(string indexName, CancellationToken cancellationToken)
    {
        try
        {
            await indexClient.GetIndexAsync(indexName, cancellationToken);
        }
        catch (RequestFailedException ex) when (ex.Status is 404)
        {
            await indexClient.CreateOrUpdateIndexAsync(IndexSchemaFactory.Create(indexName), cancellationToken: cancellationToken);
        }
    }

    private async Task DeleteIndexIfExistsAsync(string indexName, CancellationToken cancellationToken)
    {
        try
        {
            await indexClient.DeleteIndexAsync(indexName, cancellationToken);
        }
        catch (RequestFailedException ex) when (ex.Status is 404)
        {
            // Index does not exist yet; nothing to delete.
        }
    }

    private async Task UploadDocumentsAsync(string indexName, IReadOnlyCollection<RentalHouseDocument> documents, CancellationToken cancellationToken)
    {
        if (documents.Count == 0)
        {
            return;
        }

        var searchClient = indexClient.GetSearchClient(indexName);
        foreach (var batch in documents.Chunk(UploadBatchSize))
        {
            await searchClient.UploadDocumentsAsync(batch, cancellationToken: cancellationToken);
        }
    }

    private async Task<string?> GetActiveIndexAsync(CancellationToken cancellationToken)
    {
        try
        {
            var alias = await indexClient.GetAliasAsync(_options.ActiveAlias, cancellationToken);
            return alias.Value.Indexes.FirstOrDefault();
        }
        catch (RequestFailedException ex) when (ex.Status is 404)
        {
            return null;
        }
    }

    private async Task SwapAliasAsync(string targetIndex, CancellationToken cancellationToken)
    {
        // CreateOrUpdate repoints the alias to the freshly built index atomically.
        await indexClient.CreateOrUpdateAliasAsync(
            new SearchAlias(_options.ActiveAlias, targetIndex),
            cancellationToken: cancellationToken);
    }
}
