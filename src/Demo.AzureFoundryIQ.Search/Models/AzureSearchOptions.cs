namespace Demo.AzureFoundryIQ.Search.Models;

public sealed class AzureSearchOptions
{
    public const string SectionName = "AzureSearch";

    /// <summary>
    /// Azure AI Search service endpoint, e.g. https://afiq-dev-es.search.windows.net.
    /// </summary>
    public string Endpoint { get; set; } = string.Empty;

    /// <summary>
    /// Admin API key. Prefer supplying this via the AZURE_FOUNDRYIQ_ADMIN_KEY
    /// environment variable rather than committing it to configuration.
    /// </summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>
    /// Environment variable consulted for the admin key when <see cref="ApiKey"/> is not set in config.
    /// </summary>
    public string ApiKeyEnvironmentVariable { get; set; } = "AZURE_FOUNDRYIQ_ADMIN_KEY";

    public string IndexPrefix { get; set; } = "rental-houses";

    public string ActiveAlias { get; set; } = "rental-houses-active";
}
