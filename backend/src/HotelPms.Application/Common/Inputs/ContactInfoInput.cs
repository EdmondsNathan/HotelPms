namespace HotelPms.Application.Common.Inputs;

public record ContactInfoInput
{
    public string? PhoneNumber { get; init; }

    public string? EmailAddress { get; init; }

    public AddressInput? Address { get; init; }
}
