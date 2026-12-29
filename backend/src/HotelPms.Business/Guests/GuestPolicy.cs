using HotelPms.Domain.Entities;
using HotelPms.Domain.ValueObjects;

namespace HotelPms.Business.Guests;

public sealed class GuestPolicy
{
    public GuestDetailsDecision EvaluateCreate(GuestNameDetails name, GuestContactDetails contact) =>
        EvaluateDetails(new Name(name.FirstName, name.LastName), contact);

    public GuestDetailsDecision EvaluateUpdate(
        Guest current,
        GuestNameDetails? name,
        GuestContactDetails? contact)
    {
        var proposedName = name is null ? current.Name : new Name(name.FirstName, name.LastName);
        return contact is null
            ? new ApprovedGuestDetails(proposedName, current.ContactInfo)
            : EvaluateDetails(proposedName, contact);
    }

    private static GuestDetailsDecision EvaluateDetails(Name name, GuestContactDetails contact)
    {
        var address = contact.Address is { } details
            ? new Address(details.Line1, details.Line2, details.City, details.Region, details.PostalCode, details.Country)
            : null;
        var phone = contact.PhoneNumber is { } number ? new PhoneNumber(number) : null;
        var email = contact.EmailAddress is { } addressText ? new EmailAddress(addressText) : null;

        return GuestContactPolicy.TryApprove(address, phone, email, out var contactInfo)
            ? new ApprovedGuestDetails(name, contactInfo)
            : new ContactMethodRequired();
    }
}

public sealed record GuestNameDetails(string FirstName, string LastName);

public sealed record GuestContactDetails(GuestAddressDetails? Address, string? PhoneNumber, string? EmailAddress);

public sealed record GuestAddressDetails(
    string Line1, string? Line2, string City, string? Region, string? PostalCode, string Country);

public readonly union GuestDetailsDecision(ApprovedGuestDetails, ContactMethodRequired);
public sealed record ApprovedGuestDetails(Name Name, ContactInfo ContactInfo);
public sealed record ContactMethodRequired;
