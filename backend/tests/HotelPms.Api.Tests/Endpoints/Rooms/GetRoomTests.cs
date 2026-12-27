using System.Net;
using System.Text.Json;
using HotelPms.Domain.Entities;
using HotelPms.Domain.Enums;
using HotelPms.Persistence.Context;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace HotelPms.Api.Tests.Endpoints.Rooms;

[Collection("PostgreSQL integration tests")]
public class GetRoomTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task GetRoom_Successful()
    {
        var room = await SeedRoomAsync();
        using var client = CreateClient();
        using var response = await client.GetAsync($"/rooms/{room.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(room.Id, body.GetProperty("id").GetGuid());
        Assert.Equal(room.PropertyId, body.GetProperty("propertyId").GetGuid());
        Assert.Equal(room.RoomTypeId, body.GetProperty("roomTypeId").GetGuid());
        Assert.Equal(room.RoomNumber, body.GetProperty("roomNumber").GetString());
        Assert.Equal(room.HousekeepingStatus.ToString(), body.GetProperty("housekeepingStatus").GetString());
    }

    [Fact]
    public async Task UnknownId_ReturnsNotFound()
    {
        var id = Guid.CreateVersion7();
        using var client = CreateClient();
        using var response = await client.GetAsync($"/rooms/{id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal($"Room {id} was not found.", body.GetProperty("message").GetString());
    }

    [Fact]
    public async Task EmptyId_ReturnsBadRequest()
    {
        using var client = CreateClient();
        using var response = await client.GetAsync($"/rooms/{Guid.Empty}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEmpty(body.GetProperty("errors").GetProperty("Id").EnumerateArray());
    }

    [Fact]
    public async Task NonGuidId_ReturnsBadRequest()
    {
        using var client = CreateClient();
        using var response = await client.GetAsync("/rooms/not-a-guid");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<Room> SeedRoomAsync()
    {
        var property = new Property("Test Hotel", new DateOnly(2026, 12, 19), "America/Chicago");
        var roomType = new RoomType(property, "King", "One king bed", 2);
        var room = new Room("101A", HousekeepingStatus.Clean, roomType, property);
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        db.Rooms.Add(room);
        await db.SaveChangesAsync();
        return room;
    }

    private HttpClient CreateClient() =>
        fixture.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
}
