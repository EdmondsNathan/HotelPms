using HotelPms.Application.Common.Inputs.Address;

namespace HotelPms.Application.Common.Inputs.ContactInfo;

public record ContactInfoInput
{
    public string? PhoneNumber { get; init; }

    public string? EmailAddress { get; init; }

    public AddressInput? Address { get; init; }
}
