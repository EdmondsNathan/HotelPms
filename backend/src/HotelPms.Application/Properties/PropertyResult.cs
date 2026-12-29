using FluentValidation.Results;

namespace HotelPms.Application.Properties;

public sealed record PropertyValidationError(ValidationResult Errors);
public sealed record PropertyNotFound(string Message);
