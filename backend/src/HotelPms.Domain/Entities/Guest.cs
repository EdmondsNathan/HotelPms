using HotelPms.Domain.ValueObjects;

namespace HotelPms.Domain.Entities;

public class Guest
{
    // Constructors
    public Guest(string firstName, string lastName, ContactInfo contactInfo, Membership? membership = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(firstName);
        ArgumentException.ThrowIfNullOrWhiteSpace(lastName);
        ArgumentNullException.ThrowIfNull(contactInfo);

        Id = Guid.NewGuid();
        FirstName = firstName;
        LastName = lastName;
        ContactInfo = contactInfo;
        Membership = membership;
    }

    // Ef Core Constructor
    private Guest() { }

    // Primary Key
    public Guid Id { get; private set; }

    // Navigation Properties
    public Membership? Membership { get; private set; }

    // Value Objects
    public ContactInfo ContactInfo { get; private set; } = null!;
    public string FirstName { get; private set; } = null!;
    public string LastName { get; private set; } = null!;
}
