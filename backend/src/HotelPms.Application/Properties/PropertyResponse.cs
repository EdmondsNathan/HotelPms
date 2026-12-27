using HotelPms.Domain.Entities;

namespace HotelPms.Application.Properties;

public record PropertyResponse
{
    // Identity
    public required Guid Id { get; init; }

    // Scalar Properties
    public required string Name { get; init; } = null!;
    public required DateOnly BusinessDate { get; init; }
    public required string TimeZoneId { get; init; }

    // Constructors
    internal static PropertyResponse FromProperty(Property property) => new()
    {
        Id = property.Id,
        Name = property.Name,
        BusinessDate = property.BusinessDate,
        TimeZoneId = property.TimeZoneId
    };
}
