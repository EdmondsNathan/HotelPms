using System.Diagnostics.CodeAnalysis;

namespace HotelPms.Domain.ValueObjects;

public record ContactInfo
{
    // Properties
    public Address? Address { get; private init; }
    public PhoneNumber? PhoneNumber { get; private init; }
    public EmailAddress? EmailAddress { get; private init; }

    // Constructors
    public ContactInfo(Address? address, PhoneNumber? phoneNumber, EmailAddress? emailAddress)
    {
        // Validation
        if (!HasContactMethod(address, phoneNumber, emailAddress))
        {
            throw new ArgumentException("At least one contact method must not be null.");
        }

        // Construction
        Address = address;
        PhoneNumber = phoneNumber;
        EmailAddress = emailAddress;
    }

    public static bool TryCreate(
        Address? address,
        PhoneNumber? phoneNumber,
        EmailAddress? emailAddress,
        [NotNullWhen(true)] out ContactInfo? contactInfo)
    {
        contactInfo = HasContactMethod(address, phoneNumber, emailAddress)
            ? new ContactInfo(address, phoneNumber, emailAddress)
            : null;
        return contactInfo is not null;
    }

    private static bool HasContactMethod(Address? address, PhoneNumber? phoneNumber, EmailAddress? emailAddress) =>
        address is not null || phoneNumber is not null || emailAddress is not null;

    // Ef Core Constructor
    private ContactInfo() { }
}
