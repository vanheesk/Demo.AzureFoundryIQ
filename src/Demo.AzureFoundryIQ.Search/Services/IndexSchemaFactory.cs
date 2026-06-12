using Azure.Search.Documents.Indexes.Models;

namespace Demo.AzureFoundryIQ.Search.Services;

/// <summary>
/// Builds the Azure AI Search index definition for rental house documents.
/// Field names are camelCase to mirror the Elasticsearch demo and to match the
/// paths used by <see cref="SearchOptionsBuilder"/>.
/// </summary>
public static class IndexSchemaFactory
{
    public static SearchIndex Create(string indexName) =>
        new(indexName)
        {
            Fields =
            {
                new SimpleField("id", SearchFieldDataType.String) { IsKey = true, IsFilterable = true },
                new SearchableField("listingCode") { IsFilterable = true },
                new SearchableField("street"),
                new SearchableField("city"),
                new SimpleField("postalCode", SearchFieldDataType.String) { IsFilterable = true },
                new SearchableField("country"),
                new SimpleField("monthlyRent", SearchFieldDataType.Double) { IsFilterable = true, IsSortable = true },
                new SimpleField("bedrooms", SearchFieldDataType.Int32) { IsFilterable = true, IsSortable = true },
                new SimpleField("allowsPets", SearchFieldDataType.Boolean) { IsFilterable = true },
                new SimpleField("availableFrom", SearchFieldDataType.DateTimeOffset) { IsFilterable = true, IsSortable = true },
                new SearchField("occupancies", SearchFieldDataType.Collection(SearchFieldDataType.Complex))
                {
                    Fields =
                    {
                        new SimpleField("id", SearchFieldDataType.String),
                        new SimpleField("startDate", SearchFieldDataType.DateTimeOffset),
                        new SimpleField("endDate", SearchFieldDataType.DateTimeOffset),
                        new SearchField("occupants", SearchFieldDataType.Collection(SearchFieldDataType.Complex))
                        {
                            Fields =
                            {
                                new SimpleField("id", SearchFieldDataType.String),
                                new SearchableField("firstName"),
                                new SearchableField("lastName"),
                                new SimpleField("email", SearchFieldDataType.String),
                                new SimpleField("phoneNumber", SearchFieldDataType.String),
                                new SimpleField("governmentId", SearchFieldDataType.String)
                            }
                        }
                    }
                }
            }
        };
}
