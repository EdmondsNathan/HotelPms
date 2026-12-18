using System.ComponentModel.DataAnnotations;

namespace HotelPms.Application.Common.Inputs.Address;

public record AddressInput
{
    [Required]
    public required string Line1 { get; init; }

    public string? Line2 { get; init; }

    [Required]
    public required string City { get; init; }

    public string? Region { get; init; }

    public string? PostalCode { get; init; }

    [Required]
    public required string Country { get; init; }
}
