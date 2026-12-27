using System.Net;
using System.Text.Json;
using HotelPms.Domain.Entities;
using HotelPms.Persistence.Context;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace HotelPms.Api.Tests.Endpoints.RoomTypes;

[Collection("PostgreSQL integration tests")]
public class GetPropertyRoomTypesTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task ReturnsOnlyRequestedPropertyRoomTypes_OrderedByNameThenId()
    {
        var property = new Property("Test Hotel", new DateOnly(2026, 12, 19), "America/Chicago");
        var otherProperty = new Property("Other Hotel", new DateOnly(2026, 12, 19), "America/Chicago");
        var suite = new RoomType(property, "Suite", "Suite", 4);
        var king = new RoomType(property, "King", "First king room type", 2);
        var anotherKing = new RoomType(property, "King", "Second king room type", 3);
        var otherRoomType = new RoomType(otherProperty, "Double", "Two double beds", 4);
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
            db.RoomTypes.AddRange(suite, anotherKing, king, otherRoomType);
            await db.SaveChangesAsync();
        }

        using var client = CreateClient();
        using var response = await client.GetAsync($"/properties/{property.Id}/room-types");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var results = body.EnumerateArray().ToArray();
        var expected = new[] { king, anotherKing, suite }
            .OrderBy(roomType => roomType.Name)
            .ThenBy(roomType => roomType.Id)
            .ToArray();

        Assert.Equal(expected.Length, results.Length);
        for (var i = 0; i < expected.Length; i++)
        {
            Assert.Equal(expected[i].Id, results[i].GetProperty("id").GetGuid());
            Assert.Equal(property.Id, results[i].GetProperty("propertyId").GetGuid());
            Assert.Equal(expected[i].Name, results[i].GetProperty("name").GetString());
            Assert.Equal(expected[i].Description, results[i].GetProperty("description").GetString());
            Assert.Equal(expected[i].MaxOccupancy, results[i].GetProperty("maxOccupancy").GetInt32());
        }
    }

    [Fact]
    public async Task ExistingPropertyWithoutRoomTypes_ReturnsEmptyCollection()
    {
        var property = new Property("Empty Hotel", new DateOnly(2026, 12, 19), "America/Chicago");
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
            db.Properties.Add(property);
            await db.SaveChangesAsync();
        }

        using var client = CreateClient();
        using var response = await client.GetAsync($"/properties/{property.Id}/room-types");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Empty(body.EnumerateArray());
    }

    [Fact]
    public async Task UnknownProperty_ReturnsNotFound()
    {
        var id = Guid.CreateVersion7();
        using var client = CreateClient();
        using var response = await client.GetAsync($"/properties/{id}/room-types");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal($"Property {id} was not found.", body.GetProperty("message").GetString());
    }

    [Fact]
    public async Task EmptyPropertyId_ReturnsBadRequest()
    {
        using var client = CreateClient();
        using var response = await client.GetAsync($"/properties/{Guid.Empty}/room-types");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEmpty(body.GetProperty("errors").GetProperty("Id").EnumerateArray());
    }

    [Fact]
    public async Task NonGuidPropertyId_ReturnsBadRequest()
    {
        using var client = CreateClient();
        using var response = await client.GetAsync("/properties/not-a-guid/room-types");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private HttpClient CreateClient() =>
        fixture.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
}
