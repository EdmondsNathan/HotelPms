using FluentValidation.Results;
using HotelPms.Application.Common.Inputs.ContactInfo;
using HotelPms.Application.Common.Inputs.Name;
using HotelPms.Business.Guests;

namespace HotelPms.Application.Guests;

internal static class GuestDetailsMapping
{
    public static GuestNameDetails ToDetails(this NameInput name) => new(name.FirstName, name.LastName);

    public static GuestContactDetails ToDetails(this ContactInfoInput contact) =>
        new(contact.Address is { } address
                ? new GuestAddressDetails(
                    address.Line1, address.Line2, address.City, address.Region, address.PostalCode, address.Country)
                : null,
            contact.PhoneNumber,
            contact.EmailAddress);

    public static GuestValidationError ToValidationError(this ContactMethodRequired _) =>
        new(new ValidationResult([new ValidationFailure("ContactInfo", "At least one contact method is required.")]));
}
