using HotelPms.Domain.Entities;
using HotelPms.Domain.Enums;
using HotelPms.Domain.ValueObjects;

namespace HotelPms.Application.Reservations;

public record ReservationResponse
{
    // Identity
    public required Guid Id { get; init; }
    public required string ConfirmationCode { get; init; }

    // Scalar Properties
    public required DateOnly DateIn { get; init; }
    public required DateOnly DateOut { get; init; }
    public required ReservationStatus ReservationStatus { get; init; }

    // Value Objects
    public required IReadOnlyCollection<Rate> Rates { get; init; }

    // Relationships
    public required Guid GuestId { get; init; }
    public required Guid? RoomId { get; init; }
    public required Guid RoomTypeId { get; init; }

    internal static ReservationResponse FromReservation(Reservation reservation) => new()
    {
        Id = reservation.Id,
        ConfirmationCode = reservation.ConfirmationCode,
        DateIn = reservation.DateIn,
        DateOut = reservation.DateOut,
        ReservationStatus = reservation.ReservationStatus,
        Rates = reservation.Rates,
        GuestId = reservation.GuestId,
        RoomId = reservation.RoomId,
        RoomTypeId = reservation.RoomTypeId
    };
}
