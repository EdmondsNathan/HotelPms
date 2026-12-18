using System.ComponentModel.DataAnnotations;
using HotelPms.Domain.Enums;

namespace HotelPms.Application.Memberships.CreateMembership;

public record CreateMembershipCommand
{
    [Required]
    public MembershipTier MembershipTier { get; init; }
}
