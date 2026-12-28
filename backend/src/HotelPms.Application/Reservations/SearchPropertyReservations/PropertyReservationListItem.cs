using HotelPms.Domain.Enums;
using HotelPms.Domain.ValueObjects;

namespace HotelPms.Application.Reservations.SearchPropertyReservations;

public sealed record PropertyReservationListItem(
    Guid Id,
    DateOnly DateIn,
    DateOnly DateOut,
    ReservationStatus ReservationStatus,
    ICollection<Rate> Rates,
    Guid GuestId,
    Guid? RoomId,
    Guid RoomTypeId,
    string GuestName,
    string? RoomNumber);
