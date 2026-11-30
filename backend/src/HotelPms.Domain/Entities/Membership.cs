using HotelPms.Domain.Enums;

namespace HotelPms.Domain.Entities;

public class Membership
{
    // Constructors
    // Todo: Update constructor
    public Membership(MembershipTier membershipTier)
    {
        if (!Enum.IsDefined(membershipTier))
        {
            throw new ArgumentOutOfRangeException(nameof(membershipTier));
        }

        Id = Guid.NewGuid();
        MembershipTier = membershipTier;
    }

    // Ef Core Constructor
    private Membership() { }
    
    // Primary Key
    public Guid Id { get; private set; }

    // Foreign Keys
    public Guid GuestId { get; private set; }

    // Navigation Properties
    public Guest Guest { get; private set; } = null!;

    // Enums
    public MembershipTier MembershipTier { get; private set; }

}
