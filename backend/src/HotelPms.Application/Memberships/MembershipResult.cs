using FluentValidation.Results;

namespace HotelPms.Application.Memberships;

public readonly union MembershipResult<T>(
    T,
    MembershipValidationError,
    MembershipNotFound,
    MembershipConflict)
    where T : notnull;

public sealed record MembershipValidationError(ValidationResult Errors);
public sealed record MembershipNotFound(string Message);
public sealed record MembershipConflict(string Message);
