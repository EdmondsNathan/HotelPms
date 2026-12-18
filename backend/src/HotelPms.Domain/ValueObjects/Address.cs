using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace HotelPms.Domain.ValueObjects;

public record Address
{
    // Constants
    public const int MaxLength = 100;
    public const int MaxPostalCodeLength = 20;

    // Properties
    public required string Line1 { get; init; }
    public string? Line2 { get; init; }
    public required string City { get; init; }
    public string? Region { get; init; }
    public string? PostalCode { get; init; }
    public required string Country { get; init; }

    // Constructors
    [SetsRequiredMembers]
    public Address(string line1, string? line2, string city, string? region, string? postalCode, string country)
    {
        // Validation
        line1 = ParseString(line1, MaxLength);
        line2 = ParseOptionalString(line2, MaxLength);
        city = ParseString(city, MaxLength);
        region = ParseOptionalString(region, MaxLength);
        postalCode = ParseOptionalString(postalCode, MaxPostalCodeLength);
        country = ParseString(country, MaxLength);

        // Construction
        Line1 = line1;
        Line2 = line2;
        City = city;
        Region = region;
        PostalCode = postalCode;
        Country = country;
    }

    private static string ParseString(string value, int maxLength, [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
        var trimmed = value.Trim();

        ArgumentException.ThrowIfNullOrWhiteSpace(trimmed, paramName);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmed.Length, maxLength, paramName);

        return trimmed;
    }

    private static string? ParseOptionalString(string? value, int maxLength, [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
        return string.IsNullOrWhiteSpace(value) ? null : ParseString(value, maxLength, paramName);
    }
}
