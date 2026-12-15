using HotelPms.Application.Reservations;

namespace HotelPms.Application.Properties.GetPropertyReservations;

public sealed record PropertyReservationsResponse(
    IReadOnlyList<ReservationResponse> Items,
    int Page,
    int PageSize,
    bool HasNextPage);
