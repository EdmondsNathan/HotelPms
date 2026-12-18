using System.ComponentModel.DataAnnotations;
using HotelPms.Application.Common.Inputs.ContactInfo;

namespace HotelPms.Application.Guests.CreateGuest;

public record CreateGuestCommand
{
    [Required]
    public required string FirstName { get; init; }

    [Required]
    public required string LastName { get; init; }

    [Required]
    public required ContactInfoInput ContactInfo { get; init; }
}
