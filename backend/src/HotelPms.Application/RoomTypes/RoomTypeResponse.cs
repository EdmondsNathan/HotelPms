using HotelPms.Domain.Entities;

namespace HotelPms.Application.RoomTypes;

public record RoomTypeResponse
{
    // Identity
    public required Guid Id { get; init; }

    // Scalar Properties
    public required string Name { get; init; }
    public required string Description { get; init; }
    public required int MaxOccupancy { get; init; }

    // Relationships
    public required Guid PropertyId { get; init; }

    internal static RoomTypeResponse FromRoomType(RoomType roomType) => new()
    {
        Id = roomType.Id,
        Name = roomType.Name,
        Description = roomType.Description,
        MaxOccupancy = roomType.MaxOccupancy,
        PropertyId = roomType.PropertyId
    };
}
