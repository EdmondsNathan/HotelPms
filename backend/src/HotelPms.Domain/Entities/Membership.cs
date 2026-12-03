using HotelPms.Domain.Enums;

namespace HotelPms.Domain.Entities;

public class Membership
{
    // Identity
    public Guid Id { get; private set; }

    // Scalar Properties
    public MembershipTier MembershipTier { get; private set; }

    // Relationships
    public Guid GuestId { get; private set; }
    public Guest Guest { get; private set; } = null!;

    // Constructors
    public Membership(
            MembershipTier membershipTier,
            Guest guest)
    {
        // Validation
        ArgumentNullException.ThrowIfNull(guest);

        if (!Enum.IsDefined(membershipTier))
        {
            throw new ArgumentOutOfRangeException(nameof(membershipTier));
        }

        // Construction
        Id = Guid.CreateVersion7();
        MembershipTier = membershipTier;
        GuestId = guest.Id;
        Guest = guest;
    }

    // Ef Core Constructor
    private Membership() { }
}
