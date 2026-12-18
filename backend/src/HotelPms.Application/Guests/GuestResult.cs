using FluentValidation.Results;

namespace HotelPms.Application.Guests;

public readonly union GuestResult<T>(
    T,
    GuestValidationError,
    GuestNotFound,
    GuestConflict)
    where T : notnull;

public sealed record GuestValidationError(ValidationResult Errors);
public sealed record GuestNotFound(string Message);
public sealed record GuestConflict(string Message);
