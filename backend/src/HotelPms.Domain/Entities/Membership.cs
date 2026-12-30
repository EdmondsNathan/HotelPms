using HotelPms.Domain.Enums;

namespace HotelPms.Domain.Entities;

public class Membership
{
    // Identity
    public Guid Id { get; private set; }
    public string MembershipNumber { get; private set; } = null!;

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

        UpdateTier(membershipTier);

        // Construction
        Id = Guid.CreateVersion7();
        GuestId = guest.Id;
        Guest = guest;
    }

    // Ef Core Constructor
    private Membership() { }

    // Methods
    public void UpdateTier(MembershipTier membershipTier)
    {
        if (!Enum.IsDefined(membershipTier))
        {
            throw new ArgumentOutOfRangeException(nameof(membershipTier));
        }

        MembershipTier = membershipTier;
    }
}
