namespace HotelPms.Application.Reservations.GetPropertyReservations;

public sealed record PropertyReservationsResponse(
    IReadOnlyList<ReservationResponse> Items,
    int Page,
    int PageSize,
    bool HasNextPage);
