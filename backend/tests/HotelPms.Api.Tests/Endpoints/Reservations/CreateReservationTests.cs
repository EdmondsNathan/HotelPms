using System.Net;
using System.Text.Json;
using HotelPms.Domain.Entities;
using HotelPms.Domain.Enums;
using HotelPms.Domain.ValueObjects;
using HotelPms.Persistence.Context;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HotelPms.Api.Tests.Endpoints.Reservations;

[Collection("PostgreSQL integration tests")]
public class CreateReservationTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task PostReservations_Successful()
    {
        var (guestId, propertyId, roomTypeId) = await SeedReservationReferencesAsync();

        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync("/reservations", new
        {
            guestId,
            propertyId,
            roomTypeId,
            dateIn = "2026-12-03",
            dateOut = "2026-12-04"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEqual(Guid.Empty, body.GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task ConcurrentRequestsForLastRoom_CreateOneReservation()
    {
        var (firstGuestId, propertyId, roomTypeId) = await SeedReservationReferencesAsync();
        var secondGuest = new Guest(
            new Name("John", "Doe"),
            new ContactInfo(null, null, new EmailAddress("john.doe@example.com")));

        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
            var roomType = await db.RoomTypes.Include(type => type.Property)
                .SingleAsync(type => type.Id == roomTypeId);
            db.AddRange(secondGuest, new Room(HousekeepingStatus.Clean, roomType, roomType.Property));
            await db.SaveChangesAsync();
        }

        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var firstRequest = BookRoomAsync(firstGuestId);
        var secondRequest = BookRoomAsync(secondGuest.Id);
        start.SetResult();

        var responses = await Task.WhenAll(firstRequest, secondRequest);
        using var firstResponse = responses[0];
        using var secondResponse = responses[1];

        Assert.Equal(
            [HttpStatusCode.Created, HttpStatusCode.Conflict],
            responses.Select(response => response.StatusCode).Order().ToArray());

        var conflict = responses.Single(response => response.StatusCode == HttpStatusCode.Conflict);
        var body = await conflict.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Contains("room type", body.GetProperty("message").GetString(), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("unavailable", body.GetProperty("message").GetString(), StringComparison.OrdinalIgnoreCase);

        await using var verificationScope = fixture.Services.CreateAsyncScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();

        Assert.Equal(1, await verificationDb.Reservations.CountAsync(reservation =>
            reservation.PropertyId == propertyId && reservation.RoomTypeId == roomTypeId));

        async Task<HttpResponseMessage> BookRoomAsync(Guid guestId)
        {
            await start.Task;

            using var client = CreateClient();
            return await client.PostAsJsonAsync("/reservations", new
            {
                guestId,
                propertyId,
                roomTypeId,
                dateIn = "2026-12-03",
                dateOut = "2026-12-04"
            });
        }
    }

    [Theory]
    [InlineData("guestId", "Guest")]
    [InlineData("propertyId", "Property")]
    [InlineData("roomTypeId", "Room Type")]
    public async Task UnknownId_ReturnsNotFound(string jsonField, string entityName)
    {
        var (guestId, propertyId, roomTypeId) = await SeedReservationReferencesAsync();
        var unknownId = Guid.CreateVersion7();
        var request = new Dictionary<string, object>
        {
            ["guestId"] = guestId,
            ["propertyId"] = propertyId,
            ["roomTypeId"] = roomTypeId,
            ["dateIn"] = "2026-12-03",
            ["dateOut"] = "2026-12-04"
        };
        request[jsonField] = unknownId;

        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync("/reservations", request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal($"{entityName} {unknownId} was not found.", body.GetProperty("message").GetString());
    }

    [Fact]
    public async Task RoomTypeFromAnotherProperty_ReturnsBadRequest()
    {
        var (guestId, _, roomTypeId) = await SeedReservationReferencesAsync();
        var otherProperty = new Property("Other Test Hotel");
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
            db.Properties.Add(otherProperty);
            await db.SaveChangesAsync();
        }

        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync("/reservations", new
        {
            guestId,
            propertyId = otherProperty.Id,
            roomTypeId,
            dateIn = "2026-12-03",
            dateOut = "2026-12-04"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(
            "The room type must belong to the selected property.",
            body.GetProperty("message").GetString());
    }

    [Fact]
    public async Task DateOutBeforeDateIn_ReturnsBadRequest()
    {
        using var client = CreateClient();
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

    [Theory]
    [InlineData("guestId", "GuestId")]
    [InlineData("propertyId", "PropertyId")]
    [InlineData("roomTypeId", "RoomTypeId")]
    [InlineData("dateIn", "DateIn")]
    [InlineData("dateOut", "DateOut")]
    public async Task MissingField_ReturnsBadRequest(string jsonField, string errorKey)
    {
        var request = new Dictionary<string, object>
        {
            ["guestId"] = Guid.CreateVersion7(),
            ["propertyId"] = Guid.CreateVersion7(),
            ["roomTypeId"] = Guid.CreateVersion7(),
            ["dateIn"] = "2026-12-03",
            ["dateOut"] = "2026-12-04"
        };
        Assert.True(request.Remove(jsonField));

        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync("/reservations", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(
            body.GetProperty("errors").TryGetProperty(errorKey, out _),
            $"Expected a validation error for {errorKey}.");
    }

    private async Task<(Guid GuestId, Guid PropertyId, Guid RoomTypeId)> SeedReservationReferencesAsync()
    {
        var guest = new Guest(
            new Name("Jane", "Doe"),
            new ContactInfo(null, null, new EmailAddress("jane.doe@example.com")));
        var property = new Property("Test Hotel");
        var roomType = new RoomType(property, "King", "One king bed", 2);

        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        db.AddRange(guest, property, roomType);
        await db.SaveChangesAsync();

        return (guest.Id, property.Id, roomType.Id);
    }

    private HttpClient CreateClient() =>
        fixture.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
}
