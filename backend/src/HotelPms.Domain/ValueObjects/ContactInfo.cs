namespace HotelPms.Domain.ValueObjects;

public record ContactInfo
{
    // Value Objects
    // FirstName
    // LastName
    public Address? Address { get; init; }
    public string? PhoneNumber { get; init; }
    public string? EmailAddress { get; init; }
}
