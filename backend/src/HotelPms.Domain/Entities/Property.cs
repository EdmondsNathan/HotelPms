namespace HotelPms.Domain.Entities;

public class Property
{
    // Constants
    public const int MaxNameLength = 100;

    // Identity
    public Guid Id { get; private set; }

    // Scalar Properties
    public string Name { get; private set; } = null!;
    public DateOnly BusinessDate { get; private set; }
    public string TimeZoneId { get; private set; } = null!;

    // Constructors
    public Property(string name, DateOnly businessDate, string timeZoneId)
    {
        // Validation
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(name.Length, MaxNameLength, nameof(name));

        ArgumentException.ThrowIfNullOrWhiteSpace(timeZoneId);
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var zone)
            || (!zone.HasIanaId && timeZoneId != "UTC")
            || !string.Equals(zone.Id, timeZoneId, StringComparison.Ordinal))
        {
            throw new ArgumentException("Expected an IANA time zone ID.", nameof(timeZoneId));
        }

        // Construction
        Id = Guid.CreateVersion7();
        Name = name;
        BusinessDate = businessDate;
        TimeZoneId = timeZoneId;
    }

    // Ef Core Constructor
    private Property() { }
}
