using System.Text.Json;
using System.Text.Json.Nodes;
using Azure.Search.Documents;
using Azure.Search.Documents.Models;

namespace Demo.AzureFoundryIQ.Search.Services;

/// <summary>
/// Translates the demo search request (free-text term + PII toggle) into an
/// Azure AI Search <see cref="SearchOptions"/> instance, and produces a JSON
/// representation of the executed query so it stays visible in the UI and logs.
/// </summary>
public sealed class SearchOptionsBuilder
{
    // Fields the free-text term is matched against (mirrors the Elasticsearch demo).
    public static readonly string[] SearchableFields =
    [
        "listingCode",
        "street",
        "city",
        "country",
        "occupancies/occupants/firstName",
        "occupancies/occupants/lastName"
    ];

    // Non-PII fields returned when PII is excluded. Listing these (and omitting the
    // PII sub-fields) is how source filtering / masking is expressed in Azure AI Search.
    public static readonly string[] NonPiiSelectFields =
    [
        "id",
        "listingCode",
        "street",
        "city",
        "postalCode",
        "country",
        "monthlyRent",
        "bedrooms",
        "allowsPets",
        "availableFrom",
        "occupancies/id",
        "occupancies/startDate",
        "occupancies/endDate",
        "occupancies/occupants/id",
        "occupancies/occupants/firstName",
        "occupancies/occupants/lastName"
    ];

    public RentalSearchQuery Build(string? term, bool includePii)
    {
        // Azure AI Search uses "*" to match all documents.
        var searchText = string.IsNullOrWhiteSpace(term) ? "*" : term;

        var options = new SearchOptions
        {
            QueryType = SearchQueryType.Simple,
            SearchMode = SearchMode.Any,
            Size = 100,
            IncludeTotalCount = true
        };

        foreach (var field in SearchableFields)
        {
            options.SearchFields.Add(field);
        }

        if (!includePii)
        {
            foreach (var field in NonPiiSelectFields)
            {
                options.Select.Add(field);
            }
        }

        return new RentalSearchQuery(searchText, options, BuildQueryJson(searchText, includePii));
    }

    private static string BuildQueryJson(string searchText, bool includePii)
    {
        var root = new JsonObject
        {
            ["search"] = searchText,
            ["queryType"] = "simple",
            ["searchMode"] = "any",
            ["searchFields"] = new JsonArray([.. SearchableFields.Select(f => (JsonNode?)f)]),
            ["select"] = includePii
                ? "*"
                : new JsonArray([.. NonPiiSelectFields.Select(f => (JsonNode?)f)])
        };

        return root.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
    }
}

public sealed record RentalSearchQuery(string SearchText, SearchOptions Options, string QueryJson);
