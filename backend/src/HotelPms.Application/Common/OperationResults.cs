namespace HotelPms.Application.Common;

public readonly union ValidatedResult<T, TValidationError>(T, TValidationError)
    where T : notnull
    where TValidationError : notnull;

public readonly union ResourceResult<T, TValidationError, TNotFound>(T, TValidationError, TNotFound)
    where T : notnull
    where TValidationError : notnull
    where TNotFound : notnull;
