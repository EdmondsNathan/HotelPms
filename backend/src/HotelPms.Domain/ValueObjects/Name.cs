namespace HotelPms.Domain.ValueObjects;

public record Name
{
    // Constants
    public const int FirstNameMaxLength = 100;
    public const int LastNameMaxLength = 100;
    
    // Properties
    public required string FirstName { get; init; }
    public required string LastName { get; init; }

    // Constructors
    public Name(string firstName, string lastName)
    {
        // Validation
        firstName = ParseNamePart(firstName, FirstNameMaxLength);
        lastName = ParseNamePart(lastName, LastNameMaxLength);
        
        // Construction
        FirstName = firstName;
        LastName = lastName;
    }

    // Methods
    private static string ParseNamePart(string namePart, int maxLength)
    {
        var trimmed = namePart.Trim();

        ArgumentException.ThrowIfNullOrWhiteSpace(trimmed);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmed.Length, maxLength, namePart);

        return trimmed;
    }
}
