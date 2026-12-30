using HotelPms.Domain.Enums;
using HotelPms.Domain.ValueObjects;

namespace HotelPms.Application.Reservations.SearchPropertyReservations;

public sealed record PropertyReservationListItem(
    Guid Id,
    string ConfirmationCode,
    DateOnly DateIn,
    DateOnly DateOut,
    ReservationStatus ReservationStatus,
    IReadOnlyCollection<Rate> Rates,
    Guid GuestId,
    Guid? RoomId,
    Guid RoomTypeId,
    string GuestName,
    string? RoomNumber);
