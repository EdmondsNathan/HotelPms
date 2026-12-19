namespace HotelPms.Application.Reservations.SearchPropertyReservations;

public sealed record PropertyReservationsResponse(
    IReadOnlyList<ReservationResponse> Items,
    int Page,
    int PageSize,
    bool HasNextPage);
