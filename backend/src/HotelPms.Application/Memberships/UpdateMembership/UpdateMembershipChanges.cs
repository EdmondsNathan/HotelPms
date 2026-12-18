using HotelPms.Domain.Enums;

namespace HotelPms.Application.Memberships.UpdateMembership;

public sealed record UpdateMembershipChanges
{
    public MembershipTier? MembershipTier { get; init; }
}
