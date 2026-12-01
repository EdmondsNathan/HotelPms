using HotelPms.Domain.Enums;

namespace HotelPms.Domain.Entities;

public class Membership
{
    // Primary Key
    public Guid Id { get; private set; }

    // Relationships
    public Guid GuestId { get; private set; }
    public Guest Guest { get; private set; } = null!;

    // Enums
    public MembershipTier MembershipTier { get; private set; }

    // Constructors
    // Todo: Update constructor
    public Membership(MembershipTier membershipTier)
    {
        if (!Enum.IsDefined(membershipTier))
        {
            throw new ArgumentOutOfRangeException(nameof(membershipTier));
        }

        Id = Guid.CreateVersion7();
        MembershipTier = membershipTier;
    }

    // Ef Core Constructor
    private Membership() { }
}
