namespace HotelPms.Application.Reservations.SearchPropertyReservations;

public sealed record PropertyReservationsResponse(
    IReadOnlyList<PropertyReservationListItem> Items,
    int Page,
    int PageSize,
    bool HasNextPage);
