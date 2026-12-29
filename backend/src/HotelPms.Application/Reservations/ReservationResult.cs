using FluentValidation.Results;

namespace HotelPms.Application.Reservations;

public readonly union ReservationResult<T>(
    T,
    ReservationValidationError,
    ReservationNotFound,
    ReservationConflict)
    where T : notnull;

public sealed record ReservationValidationError(ValidationResult Errors);
public sealed record ReservationNotFound(
    string Message, ReservationNotFoundReason Reason = ReservationNotFoundReason.Reservation);

public enum ReservationNotFoundReason
{
    Reservation,
    Guest,
    RoomType,
    Property
}
public sealed record ReservationConflict(
    string Message, ReservationConflictReason Reason = ReservationConflictReason.RoomTypeUnavailable);

public enum ReservationConflictReason
{
    RoomTypeUnavailable,
    RoomUnavailable,
    CurrentRoomTypeUnavailable
}
