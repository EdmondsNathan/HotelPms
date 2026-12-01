namespace HotelPms.Domain.ValueObjects;

public record Money
{
    // Properties
    public required decimal Amount { get; init; }
    public required string Currency { get; init; }
}
