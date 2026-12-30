using HotelPms.Domain.Entities;
using HotelPms.Domain.Enums;

namespace HotelPms.Application.Memberships;

public record MembershipResponse
{
    // Identity
    public required Guid Id { get; init; }
    public required string MembershipNumber { get; init; }

    // Scalar Properties
    public required MembershipTier MembershipTier { get; init; }

    // Relationships
    public required Guid GuestId { get; init; }

    internal static MembershipResponse FromMembership(Membership membership) => new()
    {
        Id = membership.Id,
        MembershipNumber = membership.MembershipNumber,
        MembershipTier = membership.MembershipTier,
        GuestId = membership.GuestId
    };
}
