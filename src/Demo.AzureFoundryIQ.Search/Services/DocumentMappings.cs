using Demo.AzureFoundryIQ.Contracts.Api;
using Demo.AzureFoundryIQ.Domain.Entities;
using Demo.AzureFoundryIQ.Search.Models;

namespace Demo.AzureFoundryIQ.Search.Services;

public static class DocumentMappings
{
    public static RentalHouseDocument ToDocument(this RentalHouse rentalHouse) =>
        new()
        {
            Id = rentalHouse.Id.ToString(),
            ListingCode = rentalHouse.ListingCode,
            Street = rentalHouse.Street,
            City = rentalHouse.City,
            PostalCode = rentalHouse.PostalCode,
            Country = rentalHouse.Country,
            MonthlyRent = (double)rentalHouse.MonthlyRent,
            Bedrooms = rentalHouse.Bedrooms,
            AllowsPets = rentalHouse.AllowsPets,
            AvailableFrom = ToDateTimeOffset(rentalHouse.AvailableFrom),
            Occupancies = rentalHouse.Occupancies.Select(occupancy => new OccupancyDocument
            {
                Id = occupancy.Id.ToString(),
                StartDate = ToDateTimeOffset(occupancy.StartDate),
                EndDate = occupancy.EndDate is { } endDate ? ToDateTimeOffset(endDate) : null,
                Occupants = occupancy.Occupants.Select(occupant => new OccupantDocument
                {
                    Id = occupant.Id.ToString(),
                    FirstName = occupant.FirstName,
                    LastName = occupant.LastName,
                    Email = occupant.Email,
                    PhoneNumber = occupant.PhoneNumber,
                    GovernmentId = occupant.GovernmentId
                }).ToList()
            }).ToList()
        };

    public static RentalHouseDto ToDto(this RentalHouseDocument document) =>
        new(
            Guid.Parse(document.Id),
            document.ListingCode,
            document.Street,
            document.City,
            document.PostalCode,
            document.Country,
            (decimal)document.MonthlyRent,
            document.Bedrooms,
            document.AllowsPets,
            ToDateOnly(document.AvailableFrom),
            document.Occupancies.Select(occupancy => new OccupancyDto(
                Guid.Parse(occupancy.Id),
                ToDateOnly(occupancy.StartDate),
                occupancy.EndDate is { } endDate ? ToDateOnly(endDate) : null,
                occupancy.Occupants.Select(occupant => new OccupantDto(
                    Guid.Parse(occupant.Id),
                    occupant.FirstName,
                    occupant.LastName,
                    occupant.Email,
                    occupant.PhoneNumber,
                    occupant.GovernmentId)).ToList())).ToList());

    private static DateTimeOffset ToDateTimeOffset(DateOnly date) =>
        new(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);

    private static DateOnly ToDateOnly(DateTimeOffset value) =>
        DateOnly.FromDateTime(value.UtcDateTime);
}
