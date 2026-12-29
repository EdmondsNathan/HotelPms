using HotelPms.Domain.Enums;

namespace HotelPms.Application.Reservations.SearchPropertyReservations;

// Todo: Add optional filters RoomId, RoomTypeId, HasRoomAssigned.
public record SearchPropertyReservationsQuery(
    Guid Id,
    // Arrival and departure windows are independently optional, but each must be supplied as a pair.
    DateOnly? ArrivalFrom = null,
    DateOnly? ArrivalThrough = null,
    DateOnly? DepartureFrom = null,
    DateOnly? DepartureThrough = null,
    ReservationsView? View = null,
    // Optional Filters
    string? GuestName = null,
    Guid? MembershipId = null,
    IReadOnlyList<ReservationStatus>? Statuses = null,
    // Sorting
    ReservationsOrderBy OrderBy = ReservationsOrderBy.DateIn,
    bool Descending = false,
    // Pagination
    int Page = 1,
    int PageSize = 50,
    string? SearchText = null);
