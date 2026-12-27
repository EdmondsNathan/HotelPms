using HotelPms.Domain.Entities;

namespace HotelPms.Api.Tests.Domain;

public class PropertyTests
{
    [Theory]
    [InlineData("America/Chicago")]
    [InlineData("Etc/UTC")]
    [InlineData("UTC")]
    public void Constructor_PreservesTimeZoneId(string timeZoneId)
    {
        var property = new Property("Test Hotel", new DateOnly(2026, 12, 19), timeZoneId);

        Assert.Equal(timeZoneId, property.TimeZoneId);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("America/Unknown")]
    [InlineData("-06:00")]
    [InlineData("Central Standard Time")]
    public void Constructor_RejectsInvalidTimeZoneId(string timeZoneId)
    {
        Assert.Throws<ArgumentException>("timeZoneId",
            () => new Property("Test Hotel", new DateOnly(2026, 12, 19), timeZoneId));
    }
}
