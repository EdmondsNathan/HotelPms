using FluentValidation.Results;

namespace HotelPms.Application.RoomTypes;

public sealed record RoomTypeValidationError(ValidationResult Errors);
public sealed record RoomTypeNotFound(string Message);
