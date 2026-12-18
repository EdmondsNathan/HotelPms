using HotelPms.Domain.Entities;
using HotelPms.Domain.ValueObjects;

namespace HotelPms.Application.Guests;

public record GuestResponse
{
    // Identity
    public required Guid Id { get; init; }

    // Value Objects
    public required Name Name { get; init; }
    public required ContactInfo ContactInfo { get; init; }

    // Relationships
    public required Guid? MembershipId { get; init; }

    // Constructors
    internal static GuestResponse FromGuest(Guest guest) => new()
    {
        Id = guest.Id,
        Name = guest.Name,
        ContactInfo = guest.ContactInfo,
        MembershipId = guest.Membership?.Id
    };
}
