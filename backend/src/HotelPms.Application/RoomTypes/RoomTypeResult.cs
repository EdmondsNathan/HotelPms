using FluentValidation.Results;

namespace HotelPms.Application.RoomTypes;

public readonly union RoomTypeResult<T>(
    T,
    RoomTypeValidationError,
    RoomTypeNotFound,
    RoomTypeConflict)
    where T : notnull;

public sealed record RoomTypeValidationError(ValidationResult Errors);
public sealed record RoomTypeNotFound(string Message);
public sealed record RoomTypeConflict(string Message);
