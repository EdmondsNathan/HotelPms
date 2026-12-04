using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace HotelPms.Api.Tests.Endpoints.Reservations;

[Collection("PostgreSQL integration tests")]
public class CreateReservationTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task PostReservations_Successful()
    {
        using var client = fixture.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

        using var response = await client.PostAsJsonAsync("/reservations", new
        {
            guestId = Guid.CreateVersion7(),
            propertyId = Guid.CreateVersion7(),
            roomTypeId = Guid.CreateVersion7(),
            dateIn = "2026-12-03",
            dateOut = "2026-12-04"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        // Assert
    }

    [Fact]
    public async Task DateOutBeforeDateIn_ReturnsBadRequest()
    {
        using var client = fixture.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

        using var response = await client.PostAsJsonAsync("/reservations", new
        {
            guestId = Guid.CreateVersion7(),
            propertyId = Guid.CreateVersion7(),
            roomTypeId = Guid.CreateVersion7(),
            dateIn = "2026-12-03",
            dateOut = "2026-12-02"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.GetProperty("errors").TryGetProperty("DateOut", out _));
    }

    // Todo: Turn into Theory
    [Fact]
    public async Task MissingDateOut_ReturnsBadRequest()
    {
        using var client = fixture.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

        using var response = await client.PostAsJsonAsync("/reservations", new
        {
            guestId = Guid.CreateVersion7(),
            propertyId = Guid.CreateVersion7(),
            roomTypeId = Guid.CreateVersion7(),
            dateIn = "2026-12-03"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.GetProperty("errors").TryGetProperty("DateOut", out _));
    }
}
