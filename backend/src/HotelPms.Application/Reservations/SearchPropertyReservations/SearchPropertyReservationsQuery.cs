using HotelPms.Domain.Enums;

namespace HotelPms.Application.Reservations.SearchPropertyReservations;

// Todo: Add optional filters RoomId, RoomTypeId, HasRoomAssigned.
public record SearchPropertyReservationsQuery(
    Guid Id,
    DateOnly? StartDate = null,
    DateOnly? EndDate = null,
    ReservationsDateFilter? DateFilter = null,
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
    string? SearchText = null,
    string? MembershipNumber = null);
