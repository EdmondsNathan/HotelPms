namespace HotelPms.Domain.ValueObjects;

public record EmailAddress
{
    // Constants
    public const int MaxLength = 100;
    
    // Properties
    public string Value { get; init; }
    
    // Constructors
    public EmailAddress(string emailAddress)
    {
        var trimmed = emailAddress.Trim();

        // Validation
        ArgumentException.ThrowIfNullOrWhiteSpace(trimmed, nameof(emailAddress));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmed.Length, MaxLength, nameof(emailAddress));
        // Todo: Validate email

        // Construction
        Value = trimmed;
    }
}
