namespace Demo.AzureFoundryIQ.Search.Models;

public sealed class RentalHouseDocument
{
    // Azure AI Search document keys must be strings (the rental Guid serialized as text).
    public string Id { get; set; } = string.Empty;
    public string ListingCode { get; set; } = string.Empty;
    public string Street { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;

    // Azure AI Search has no decimal type; monetary values are stored as Edm.Double.
    public double MonthlyRent { get; set; }
    public int Bedrooms { get; set; }
    public bool AllowsPets { get; set; }

    // Azure AI Search has no date-only type; dates are stored as Edm.DateTimeOffset (UTC midnight).
    public DateTimeOffset AvailableFrom { get; set; }
    public List<OccupancyDocument> Occupancies { get; set; } = [];
}

public sealed class OccupancyDocument
{
    public string Id { get; set; } = string.Empty;
    public DateTimeOffset StartDate { get; set; }
    public DateTimeOffset? EndDate { get; set; }
    public List<OccupantDocument> Occupants { get; set; } = [];
}

public sealed class OccupantDocument
{
    public string Id { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public string? GovernmentId { get; set; }
}
