using HotelPms.Domain.Enums;
using HotelPms.Domain.ValueObjects;

namespace HotelPms.Application.Reservations.GetReservation;

public record GetReservationResponse
{
    // Identity
    public required Guid Id { get; init; }
    
    // Scalar Properties
    public required DateOnly DateIn { get; init; }
    public required DateOnly DateOut { get; init; }
    public required ReservationStatus ReservationStatus { get; init; }

    // Value Objects
    public required ICollection<Rate> Rates { get; init; }

    // Relationships
    public required Guid GuestId { get; init; }
    public required Guid PropertyId { get; init; }
    public required Guid? RoomId { get; init; }
    public required Guid RoomTypeId { get; init; }
}
