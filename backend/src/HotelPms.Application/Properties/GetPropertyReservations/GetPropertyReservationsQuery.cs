namespace HotelPms.Application.Properties.GetPropertyReservations;

public record GetPropertyReservationsQuery(
    Guid Id,
    DateOnly? StartDate = null,
    DateOnly? EndDate = null,
    int Page = 1,
    int PageSize = 50);
