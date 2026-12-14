namespace HotelPms.Application.Properties.GetPropertyReservations;

// Todo: Add more filters(Guest name, Membership id, reservation status)
public record GetPropertyReservationsQuery(
    Guid Id,
    DateOnly? StartDate = null,
    DateOnly? EndDate = null,
    int Page = 1,
    int PageSize = 50);
