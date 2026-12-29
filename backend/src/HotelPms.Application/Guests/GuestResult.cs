using FluentValidation.Results;

namespace HotelPms.Application.Guests;

public sealed record GuestValidationError(ValidationResult Errors);
public sealed record GuestNotFound(string Message);
