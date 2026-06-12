using System.Text.Json;
using Azure;
using Azure.Core.Serialization;
using Azure.Search.Documents;
using Azure.Search.Documents.Indexes;
using Demo.AzureFoundryIQ.Search.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Demo.AzureFoundryIQ.Search.Services;

public static class SearchServiceCollectionExtensions
{
    public static IServiceCollection AddSearch(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<AzureSearchOptions>(configuration.GetSection(AzureSearchOptions.SectionName));

        services.AddSingleton(serviceProvider =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<AzureSearchOptions>>().Value;

            if (string.IsNullOrWhiteSpace(options.Endpoint))
            {
                throw new InvalidOperationException(
                    $"Azure AI Search endpoint is missing. Set '{AzureSearchOptions.SectionName}:Endpoint'.");
            }

            // Prefer the configured key, otherwise read from the environment variable
            // (so the admin key never has to be committed to configuration).
            var apiKey = !string.IsNullOrWhiteSpace(options.ApiKey)
                ? options.ApiKey
                : Environment.GetEnvironmentVariable(options.ApiKeyEnvironmentVariable);

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                throw new InvalidOperationException(
                    $"Azure AI Search admin key is missing. Set '{AzureSearchOptions.SectionName}:ApiKey' " +
                    $"or the '{options.ApiKeyEnvironmentVariable}' environment variable.");
            }

            // camelCase serializer so document properties and index field names line up.
            var clientOptions = new SearchClientOptions
            {
                Serializer = new JsonObjectSerializer(new JsonSerializerOptions(JsonSerializerDefaults.Web))
            };

            return new SearchIndexClient(new Uri(options.Endpoint), new AzureKeyCredential(apiKey), clientOptions);
        });

        services.AddSingleton<SearchOptionsBuilder>();
        services.AddSingleton<IRentalSearchService, RentalSearchService>();
        return services;
    }
}
