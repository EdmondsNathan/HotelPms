using HotelPms.Domain.ValueObjects;

namespace HotelPms.Domain.Entities;

public class Guest
{
    // Identity
    public Guid Id { get; private set; }

    // Value Objects
    public Name Name { get; private set; } = null!;
    public ContactInfo ContactInfo { get; private set; } = null!;

    // Relationships
    public Membership? Membership { get; private set; }

    // Constructors
    public Guest(
        Name name,
        ContactInfo contactInfo,
        Membership? membership = null)
    {
        // Validation
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(contactInfo);

        // Construction
        Id = Guid.CreateVersion7();
        Membership = membership;
        Name = name;
        ContactInfo = contactInfo;
    }

    // Ef Core Constructor
    private Guest() { }

    // Methods
    public void UpdateDetails(Name name, ContactInfo contactInfo)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(contactInfo);

        Name = name;
        ContactInfo = contactInfo;
    }
}
