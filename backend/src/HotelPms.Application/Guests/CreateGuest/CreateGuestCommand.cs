using System.ComponentModel.DataAnnotations;
using HotelPms.Application.Common.Inputs.ContactInfo;
using HotelPms.Application.Common.Inputs.Name;

namespace HotelPms.Application.Guests.CreateGuest;

public record CreateGuestCommand
{
    [Required]
    public required NameInput Name { get; init; }

    [Required]
    public required ContactInfoInput ContactInfo { get; init; }
}
