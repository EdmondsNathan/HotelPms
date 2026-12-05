using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace HotelPms.Domain.ValueObjects;

public record Name
{
    // Constants
    public const int MaxLength = 100;

    // Properties
    public required string FirstName { get; init; }
    public required string LastName { get; init; }

    // Constructors
    [SetsRequiredMembers]
    public Name(string firstName, string lastName)
    {
        // Validation
        firstName = ParseNamePart(firstName, MaxLength);
        lastName = ParseNamePart(lastName, MaxLength);

        // Construction
        FirstName = firstName;
        LastName = lastName;
    }

    // Methods
    private static string ParseNamePart(string namePart, int maxLength, [CallerArgumentExpression(nameof(namePart))] string? paramName = null)
    {
        var trimmed = namePart.Trim();

        ArgumentException.ThrowIfNullOrWhiteSpace(trimmed, paramName);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmed.Length, maxLength, paramName);

        return trimmed;
    }
}
