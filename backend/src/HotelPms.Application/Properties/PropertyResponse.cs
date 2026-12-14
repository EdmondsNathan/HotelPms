using HotelPms.Domain.Entities;

namespace HotelPms.Application.Properties;

public record PropertyResponse
{
    // Identity
    public required Guid Id { get; init; }

    // Scalar Properties
    public required string Name { get; private set; } = null!;

    // Constructors
    internal static PropertyResponse FromProperty(Property property) => new()
    {
        Id = property.Id,
        Name = property.Name
    };
}
