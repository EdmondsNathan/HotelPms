using FluentValidation.Results;

namespace HotelPms.Application.Properties;

public readonly union PropertyResult<T>(
    T,
    PropertyValidationError,
    PropertyNotFound,
    PropertyConflict)
    where T : notnull;

public sealed record PropertyValidationError(ValidationResult Errors);
public sealed record PropertyNotFound(string Message);
public sealed record PropertyConflict(string Message);
