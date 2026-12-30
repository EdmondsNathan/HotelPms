using HotelPms.Domain.Entities;

namespace HotelPms.Application.Reservations.SearchPropertyReservations;

internal static class PropertyReservationProjection
{
    internal static IQueryable<PropertyReservationListItem> ProjectListItems(this IQueryable<Reservation> reservations) =>
        reservations.Select(r => new PropertyReservationListItem(
            r.Id,
            r.ConfirmationCode,
            r.DateIn,
            r.DateOut,
            r.ReservationStatus,
            r.Rates,
            r.GuestId,
            r.RoomId,
            r.RoomTypeId,
            r.Guest.Name.FirstName + " " + r.Guest.Name.LastName,
            r.Room == null ? null : r.Room.RoomNumber));
}
