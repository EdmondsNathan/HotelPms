using HotelPms.Application.Common.Inputs.ContactInfo;
using HotelPms.Application.Common.Inputs.Name;

namespace HotelPms.Application.Guests.UpdateGuest;

public sealed record UpdateGuestChanges
{
    public NameInput? Name { get; init; }
    public ContactInfoInput? ContactInfo { get; init; }
}
