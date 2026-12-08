using FluentValidation.Results;

namespace HotelPms.Application.Reservations;

public readonly union ReservationResult<T>(
    T,
    ReservationValidationError,
    ReservationNotFound,
    ReservationConflict)
    where T : notnull;

public sealed record ReservationValidationError(ValidationResult Errors);
public sealed record ReservationNotFound(string Message);
public sealed record ReservationConflict(string Message);
