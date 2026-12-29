using HotelPms.Domain.Entities;

namespace HotelPms.Business.Memberships;

public sealed class MembershipPolicy
{
    public MembershipRejection? EvaluateCreate(Guest guest) =>
        guest.Membership is null ? null : MembershipRejection.GuestAlreadyHasMembership;
}

public enum MembershipRejection
{
    GuestAlreadyHasMembership
}
