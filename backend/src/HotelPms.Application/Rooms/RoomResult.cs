using FluentValidation.Results;

namespace HotelPms.Application.Rooms;

public readonly union RoomResult<T>(
    T,
    RoomValidationError,
    RoomNotFound,
    RoomConflict)
    where T : notnull;

public sealed record RoomValidationError(ValidationResult Errors);
public sealed record RoomNotFound(string Message);
public sealed record RoomConflict(string Message);
