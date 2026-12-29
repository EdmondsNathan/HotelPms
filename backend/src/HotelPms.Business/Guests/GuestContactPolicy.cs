using System.Diagnostics.CodeAnalysis;
using HotelPms.Domain.ValueObjects;

namespace HotelPms.Business.Guests;

internal static class GuestContactPolicy
{
    public static bool TryApprove(
        Address? address,
        PhoneNumber? phone,
        EmailAddress? email,
        [NotNullWhen(true)] out ContactInfo? contactInfo) =>
        ContactInfo.TryCreate(address, phone, email, out contactInfo);
}
