using System.Net;
using System.Text.Json;
using HotelPms.Domain.Entities;
using HotelPms.Domain.Enums;
using HotelPms.Persistence.Context;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace HotelPms.Api.Tests.Endpoints.Rooms;

[Collection("PostgreSQL integration tests")]
public class GetRoomTypeRoomsTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task ReturnsOnlyRequestedRooms_OrderedByRoomNumberThenId()
    {
        var property = new Property("Test Hotel", new DateOnly(2026, 12, 19), "America/Chicago");
        var otherProperty = new Property("Other Hotel", new DateOnly(2026, 12, 19), "America/Chicago");
        var roomType = new RoomType(property, "King", "One king bed", 2);
        var siblingRoomType = new RoomType(property, "Queen", "One queen bed", 2);
        var otherRoomType = new RoomType(otherProperty, "King", "One king bed", 2);
        var first = new Room("101", HousekeepingStatus.Dirty, roomType, property);
        var second = new Room("201", HousekeepingStatus.Clean, roomType, property);
        var sibling = new Room("150", HousekeepingStatus.Clean, siblingRoomType, property);
        var other = new Room("101", HousekeepingStatus.Clean, otherRoomType, otherProperty);
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
            db.Rooms.AddRange(second, sibling, first, other);
            await db.SaveChangesAsync();
        }

        using var client = CreateClient();
        using var response = await client.GetAsync($"/room-types/{roomType.Id}/rooms");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var results = body.EnumerateArray().ToArray();
        var expected = new[] { first, second };

        Assert.Equal(expected.Length, results.Length);
        for (var i = 0; i < expected.Length; i++)
        {
            Assert.Equal(expected[i].Id, results[i].GetProperty("id").GetGuid());
            Assert.Equal(expected[i].PropertyId, results[i].GetProperty("propertyId").GetGuid());
            Assert.Equal(expected[i].RoomTypeId, results[i].GetProperty("roomTypeId").GetGuid());
            Assert.Equal(expected[i].RoomNumber, results[i].GetProperty("roomNumber").GetString());
            Assert.Equal(expected[i].HousekeepingStatus.ToString(), results[i].GetProperty("housekeepingStatus").GetString());
        }
    }

    [Fact]
    public async Task ExistingRoomTypeWithoutRooms_ReturnsEmptyCollection()
    {
        var roomType = new RoomType(new Property("Empty Hotel", new DateOnly(2026, 12, 19), "America/Chicago"), "King", "One king bed", 2);
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
            db.RoomTypes.Add(roomType);
            await db.SaveChangesAsync();
        }

        using var client = CreateClient();
        using var response = await client.GetAsync($"/room-types/{roomType.Id}/rooms");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Empty(body.EnumerateArray());
    }

    [Fact]
    public async Task UnknownRoomType_ReturnsNotFound()
    {
        var id = Guid.CreateVersion7();
        using var client = CreateClient();
        using var response = await client.GetAsync($"/room-types/{id}/rooms");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal($"Room Type {id} was not found.", body.GetProperty("message").GetString());
    }

    [Fact]
    public async Task EmptyId_ReturnsBadRequest()
    {
        using var client = CreateClient();
        using var response = await client.GetAsync($"/room-types/{Guid.Empty}/rooms");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEmpty(body.GetProperty("errors").GetProperty("Id").EnumerateArray());
    }

    [Fact]
    public async Task NonGuidId_ReturnsBadRequest()
    {
        using var client = CreateClient();
        using var response = await client.GetAsync("/room-types/not-a-guid/rooms");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private HttpClient CreateClient() =>
        fixture.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
}
