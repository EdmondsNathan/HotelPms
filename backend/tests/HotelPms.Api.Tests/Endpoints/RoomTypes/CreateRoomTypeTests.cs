using System.Net;
using System.Text.Json;
using HotelPms.Domain.Entities;
using HotelPms.Persistence.Context;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HotelPms.Api.Tests.Endpoints.RoomTypes;

[Collection("PostgreSQL integration tests")]
public class CreateRoomTypeTests(PostgresTestFixture fixture)
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CreateRoomType_Successful(bool useMaximumLengths)
    {
        var property = await SeedPropertyAsync();
        var name = useMaximumLengths ? new string('N', RoomType.MaxNameLength) : "King";
        var description = useMaximumLengths ? new string('D', RoomType.MaxDescriptionLength) : "One king bed";
        const int maxOccupancy = 2;
        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync($"/properties/{property.Id}/room-types", new
        {
            name,
            description,
            maxOccupancy
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = body.GetProperty("id").GetGuid();
        Assert.NotEqual(Guid.Empty, id);
        Assert.Equal($"/room-types/{id}", response.Headers.Location?.OriginalString);

        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        var saved = await db.RoomTypes.SingleAsync(roomType => roomType.Id == id);
        Assert.Equal(property.Id, saved.PropertyId);
        Assert.Equal(name, saved.Name);
        Assert.Equal(description, saved.Description);
        Assert.Equal(maxOccupancy, saved.MaxOccupancy);

        using var getResponse = await client.GetAsync(response.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
    }

    [Theory]
    [InlineData("Name", "")]
    [InlineData("Name", " ")]
    [InlineData("Description", "")]
    [InlineData("Description", " ")]
    public async Task EmptyText_ReturnsBadRequest(string field, string value)
    {
        var request = ValidRequest();
        request[field] = value;
        await AssertInvalidRequestAsync(request, field);
    }

    [Theory]
    [InlineData("Name", RoomType.MaxNameLength)]
    [InlineData("Description", RoomType.MaxDescriptionLength)]
    public async Task ExcessiveLength_ReturnsBadRequest(string field, int maxLength)
    {
        var request = ValidRequest();
        request[field] = new string('X', maxLength + 1);
        await AssertInvalidRequestAsync(request, field);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task InvalidOccupancy_ReturnsBadRequest(int occupancy)
    {
        var request = ValidRequest();
        request["MaxOccupancy"] = occupancy;
        await AssertInvalidRequestAsync(request, "MaxOccupancy");
    }

    [Theory]
    [InlineData("Name")]
    [InlineData("Description")]
    [InlineData("MaxOccupancy")]
    public async Task MissingField_ReturnsBadRequest(string field)
    {
        var property = await SeedPropertyAsync();
        var request = ValidRequest();
        request.Remove(field);
        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync($"/properties/{property.Id}/room-types", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await AssertNoRoomTypesAsync(property.Id);
    }

    [Fact]
    public async Task UnknownProperty_ReturnsNotFound()
    {
        var id = Guid.CreateVersion7();
        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync($"/properties/{id}/room-types", ValidRequest());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal($"Property {id} was not found.", body.GetProperty("message").GetString());
    }

    [Fact]
    public async Task EmptyPropertyId_ReturnsBadRequest()
    {
        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync($"/properties/{Guid.Empty}/room-types", ValidRequest());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEmpty(body.GetProperty("errors").GetProperty("PropertyId").EnumerateArray());
    }

    [Fact]
    public async Task NonGuidPropertyId_ReturnsBadRequest()
    {
        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync("/properties/not-a-guid/room-types", ValidRequest());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task AssertInvalidRequestAsync(Dictionary<string, object> request, string field)
    {
        var property = await SeedPropertyAsync();
        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync($"/properties/{property.Id}/room-types", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEmpty(body.GetProperty("errors").GetProperty(field).EnumerateArray());
        await AssertNoRoomTypesAsync(property.Id);
    }

    private async Task AssertNoRoomTypesAsync(Guid propertyId)
    {
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        Assert.False(await db.RoomTypes.AnyAsync(roomType => roomType.PropertyId == propertyId));
    }

    private async Task<Property> SeedPropertyAsync()
    {
        var property = new Property("Test Hotel", new DateOnly(2026, 12, 19), "America/Chicago");
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        db.Properties.Add(property);
        await db.SaveChangesAsync();
        return property;
    }

    private static Dictionary<string, object> ValidRequest() => new()
    {
        ["Name"] = "King",
        ["Description"] = "One king bed",
        ["MaxOccupancy"] = 2
    };

    private HttpClient CreateClient() =>
        fixture.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
}
