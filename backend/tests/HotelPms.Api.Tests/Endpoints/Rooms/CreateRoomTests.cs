using System.Net;
using System.Text.Json;
using HotelPms.Domain.Entities;
using HotelPms.Domain.Enums;
using HotelPms.Persistence.Context;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HotelPms.Api.Tests.Endpoints.Rooms;

[Collection("PostgreSQL integration tests")]
public class CreateRoomTests(PostgresTestFixture fixture)
{
    [Theory]
    [InlineData(HousekeepingStatus.Clean, false)]
    [InlineData(HousekeepingStatus.Dirty, true)]
    public async Task CreateRoom_Successful(HousekeepingStatus housekeepingStatus, bool useMaximumLength)
    {
        var roomType = await SeedRoomTypeAsync();
        var roomNumber = useMaximumLength ? new string('1', Room.MaxRoomNumberLength) : "101A";
        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync($"/room-types/{roomType.Id}/rooms", new
        {
            roomNumber = $"  {roomNumber}  ",
            housekeepingStatus = housekeepingStatus.ToString()
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = body.GetProperty("id").GetGuid();
        Assert.NotEqual(Guid.Empty, id);
        Assert.Equal($"/rooms/{id}", response.Headers.Location?.OriginalString);

        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        var saved = await db.Rooms.SingleAsync(room => room.Id == id);
        Assert.Equal(roomType.Id, saved.RoomTypeId);
        Assert.Equal(roomType.PropertyId, saved.PropertyId);
        Assert.Equal(roomNumber, saved.RoomNumber);
        Assert.Equal(housekeepingStatus, saved.HousekeepingStatus);

        using var getResponse = await client.GetAsync(response.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
    }

    [Fact]
    public async Task UnknownHousekeepingStatusName_ReturnsBadRequest()
    {
        var roomType = await SeedRoomTypeAsync();
        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync(
            $"/room-types/{roomType.Id}/rooms", new { roomNumber = "101", housekeepingStatus = "Unknown" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task DuplicateRoomNumberAtSameProperty_ReturnsConflict()
    {
        var (firstRoomType, secondRoomType) = await SeedRoomTypesAsync(sameProperty: true);
        using var client = CreateClient();
        using var first = await client.PostAsJsonAsync($"/room-types/{firstRoomType.Id}/rooms", ValidRequest());
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var request = ValidRequest();
        request["roomNumber"] = " 101A ";
        using var second = await client.PostAsJsonAsync($"/room-types/{secondRoomType.Id}/rooms", request);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        var body = await second.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("room_number_already_exists", body.GetProperty("code").GetString());
        Assert.Equal("Room number 101A already exists at this property.", body.GetProperty("detail").GetString());
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        Assert.Equal(1, await db.Rooms.CountAsync(room => room.PropertyId == firstRoomType.PropertyId));
    }

    [Fact]
    public async Task SameRoomNumberAtDifferentProperties_Successful()
    {
        var (firstRoomType, secondRoomType) = await SeedRoomTypesAsync(sameProperty: false);
        using var client = CreateClient();
        using var first = await client.PostAsJsonAsync($"/room-types/{firstRoomType.Id}/rooms", ValidRequest());
        using var second = await client.PostAsJsonAsync($"/room-types/{secondRoomType.Id}/rooms", ValidRequest());

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        Assert.Equal(2, await db.Rooms.CountAsync(room => room.PropertyId == firstRoomType.PropertyId
            || room.PropertyId == secondRoomType.PropertyId));
    }

    [Fact]
    public async Task ConcurrentCreatesAtSameProperty_OnlyOneSucceeds()
    {
        var (firstRoomType, secondRoomType) = await SeedRoomTypesAsync(sameProperty: true);
        using var client = CreateClient();
        var responses = await Task.WhenAll(
            client.PostAsJsonAsync($"/room-types/{firstRoomType.Id}/rooms", ValidRequest()),
            client.PostAsJsonAsync($"/room-types/{secondRoomType.Id}/rooms", ValidRequest()));
        using var first = responses[0];
        using var second = responses[1];

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Conflict);
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        Assert.Equal(1, await db.Rooms.CountAsync(room => room.PropertyId == firstRoomType.PropertyId));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task EmptyRoomNumber_ReturnsBadRequest(string roomNumber)
    {
        var request = ValidRequest();
        request["roomNumber"] = roomNumber;
        await AssertInvalidRequestAsync(request, "roomNumber");
    }

    [Fact]
    public async Task ExcessiveRoomNumberLength_ReturnsBadRequest()
    {
        var request = ValidRequest();
        request["roomNumber"] = new string('1', Room.MaxRoomNumberLength + 1);
        await AssertInvalidRequestAsync(request, "roomNumber");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(99)]
    public async Task InvalidHousekeepingStatus_ReturnsBadRequest(int status)
    {
        var request = ValidRequest();
        request["housekeepingStatus"] = status;
        await AssertInvalidRequestAsync(request, "housekeepingStatus");
    }

    [Theory]
    [InlineData("roomNumber")]
    [InlineData("housekeepingStatus")]
    public async Task MissingField_ReturnsBadRequest(string field)
    {
        var roomType = await SeedRoomTypeAsync();
        var request = ValidRequest();
        request.Remove(field);
        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync($"/room-types/{roomType.Id}/rooms", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await AssertNoRoomsAsync(roomType.Id);
    }

    [Fact]
    public async Task UnknownRoomType_ReturnsNotFound()
    {
        var id = Guid.CreateVersion7();
        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync($"/room-types/{id}/rooms", ValidRequest());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal($"Room Type {id} was not found.", body.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task EmptyRoomTypeId_ReturnsBadRequest()
    {
        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync($"/room-types/{Guid.Empty}/rooms", ValidRequest());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEmpty(body.GetProperty("errors").GetProperty("roomTypeId").EnumerateArray());
    }

    [Fact]
    public async Task NonGuidRoomTypeId_ReturnsBadRequest()
    {
        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync("/room-types/not-a-guid/rooms", ValidRequest());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task AssertInvalidRequestAsync(Dictionary<string, object> request, string field)
    {
        var roomType = await SeedRoomTypeAsync();
        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync($"/room-types/{roomType.Id}/rooms", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEmpty(body.GetProperty("errors").GetProperty(field).EnumerateArray());
        await AssertNoRoomsAsync(roomType.Id);
    }

    private async Task AssertNoRoomsAsync(Guid roomTypeId)
    {
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        Assert.False(await db.Rooms.AnyAsync(room => room.RoomTypeId == roomTypeId));
    }

    private async Task<RoomType> SeedRoomTypeAsync()
    {
        var roomType = new RoomType(new Property("Test Hotel", new DateOnly(2026, 12, 19), "America/Chicago"), "King", "One king bed", 2);
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        db.RoomTypes.Add(roomType);
        await db.SaveChangesAsync();
        return roomType;
    }

    private async Task<(RoomType, RoomType)> SeedRoomTypesAsync(bool sameProperty)
    {
        var firstProperty = new Property("Test Hotel", new DateOnly(2026, 12, 19), "America/Chicago");
        var secondProperty = sameProperty ? firstProperty : new Property("Other Hotel", new DateOnly(2026, 12, 19), "America/Chicago");
        var firstRoomType = new RoomType(firstProperty, "King", "One king bed", 2);
        var secondRoomType = new RoomType(secondProperty, "Queen", "One queen bed", 2);
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        db.RoomTypes.AddRange(firstRoomType, secondRoomType);
        await db.SaveChangesAsync();
        return (firstRoomType, secondRoomType);
    }

    private static Dictionary<string, object> ValidRequest() => new()
    {
        ["roomNumber"] = "101A",
        ["housekeepingStatus"] = HousekeepingStatus.Clean
    };

    private HttpClient CreateClient() =>
        fixture.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
}
