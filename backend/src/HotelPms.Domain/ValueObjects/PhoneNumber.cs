namespace HotelPms.Domain.ValueObjects;

public record PhoneNumber
{
    // Properties
    public string Value { get; init; }

    // Constructors
    public PhoneNumber(string phoneNumber)
    {
        var trimmed = phoneNumber.Trim();

        // Validation
        ArgumentException.ThrowIfNullOrWhiteSpace(trimmed);
        // Todo: Validate phone number

        // Construction
        Value = trimmed;
    }
}
