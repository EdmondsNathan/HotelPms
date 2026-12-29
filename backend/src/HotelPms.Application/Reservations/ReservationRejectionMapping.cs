using FluentValidation.Results;
using HotelPms.Business.Reservations;

namespace HotelPms.Application.Reservations;

internal static class ReservationRejectionMapping
{
    internal static ReservationResult<T> ToResult<T>(this ReservationRejection rejection) where T : notnull =>
        rejection switch
        {
            ReservationRejection.CheckoutBeforeCheckIn =>
                Invalid("DateOut", "Date Out cannot be earlier than Date In."),
            ReservationRejection.ArrivalBeforeBusinessDate =>
                Invalid("DateIn", "Arrival cannot be before the property's business date."),
            ReservationRejection.DepartureBeforeBusinessDate =>
                Invalid("DateOut", "Departure cannot be before the property's business date for an In House reservation."),
            ReservationRejection.RoomTypeOutsideProperty =>
                Invalid("RoomTypeId", "The room type must belong to the reservation's current property."),
            ReservationRejection.RoomIncompatible =>
                Invalid("RoomId", "Choose a room that matches the reservation's property and room type."),
            ReservationRejection.AssignmentRequired =>
                Invalid("RoomId", "Choose a matching room to keep the reservation assigned."),
            ReservationRejection.UnassignmentNotAllowed =>
                Invalid("RoomId", "Only upcoming reservations can be unassigned."),
            ReservationRejection.NoAssignmentToCorrect =>
                Invalid("RoomId", "There is no existing room assignment to correct."),
            ReservationRejection.RoomTypeUnavailable =>
                new ReservationConflict("The room type is unavailable for the requested dates"),
            ReservationRejection.RoomUnavailable =>
                new ReservationConflict("The room is unavailable for the requested dates.", ReservationConflictReason.RoomUnavailable),
            _ => throw new ArgumentOutOfRangeException(nameof(rejection), rejection, null)
        };

    private static ReservationValidationError Invalid(string field, string message) =>
        new(new ValidationResult([new ValidationFailure(field, message)]));
}
