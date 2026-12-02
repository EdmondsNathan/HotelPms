namespace HotelPms.Domain.ValueObjects;

public record ContactInfo
{
    // Properties
    public Address? Address { get; init; }
    public PhoneNumber? PhoneNumber { get; init; }
    public EmailAddress? EmailAddress { get; init; }

    // Constructors
    public ContactInfo(Address? address, PhoneNumber? phoneNumber, EmailAddress? emailAddress)
    {
        // Validation
        if (address is null && phoneNumber is null && emailAddress is null)
        {
            throw new ArgumentException("At least one contact method must not be null.");
        }

        // Construction
        Address = address;
        PhoneNumber = phoneNumber;
        EmailAddress = emailAddress;
    }

    // EF Core Constructor
    private ContactInfo() { }
}
