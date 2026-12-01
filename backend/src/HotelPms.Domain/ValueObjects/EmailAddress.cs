namespace HotelPms.Domain.ValueObjects;

public record EmailAddress
{
    // Properties
    public string Value { get; init; }
    
    // Constructors
    public EmailAddress(string emailAddress)
    {
        var trimmed = emailAddress.Trim();

        // Validation
        ArgumentException.ThrowIfNullOrWhiteSpace(trimmed);
        // Todo: Validate email

        // Construction
        Value = trimmed;
    }
}
