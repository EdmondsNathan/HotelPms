using System.Net;
using System.Text.Json;
using HotelPms.Domain.Entities;
using HotelPms.Persistence.Context;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace HotelPms.Api.Tests.Endpoints.RoomTypes;

[Collection("PostgreSQL integration tests")]
public class GetRoomTypeTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task GetRoomType_Successful()
    {
        var roomType = await SeedRoomTypeAsync();
        using var client = CreateClient();
        using var response = await client.GetAsync($"/room-types/{roomType.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(roomType.Id, body.GetProperty("id").GetGuid());
        Assert.Equal(roomType.PropertyId, body.GetProperty("propertyId").GetGuid());
        Assert.Equal(roomType.Name, body.GetProperty("name").GetString());
        Assert.Equal(roomType.Description, body.GetProperty("description").GetString());
        Assert.Equal(roomType.MaxOccupancy, body.GetProperty("maxOccupancy").GetInt32());
    }

    [Fact]
    public async Task UnknownId_ReturnsNotFound()
    {
        var id = Guid.CreateVersion7();
        using var client = CreateClient();
        using var response = await client.GetAsync($"/room-types/{id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal($"Room Type {id} was not found.", body.GetProperty("message").GetString());
    }

    [Fact]
    public async Task EmptyId_ReturnsBadRequest()
    {
        using var client = CreateClient();
        using var response = await client.GetAsync($"/room-types/{Guid.Empty}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEmpty(body.GetProperty("errors").GetProperty("Id").EnumerateArray());
    }

    [Fact]
    public async Task NonGuidId_ReturnsBadRequest()
    {
        using var client = CreateClient();
        using var response = await client.GetAsync("/room-types/not-a-guid");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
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

    private HttpClient CreateClient() =>
        fixture.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
}
