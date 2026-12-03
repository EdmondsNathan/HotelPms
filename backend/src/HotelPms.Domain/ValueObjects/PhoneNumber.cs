namespace HotelPms.Domain.ValueObjects;

public record PhoneNumber
{
    //Constants
    public const int MaxLength = 20;

    // Properties
    public string Value { get; init; }

    // Constructors
    public PhoneNumber(string phoneNumber)
    {
        var trimmed = phoneNumber.Trim();

        // Validation
        ArgumentException.ThrowIfNullOrWhiteSpace(trimmed, nameof(phoneNumber));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmed.Length, MaxLength, nameof(phoneNumber));
        // Todo: Validate phone number

        // Construction
        Value = trimmed;
    }
}
