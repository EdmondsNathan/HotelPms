using System.Net;
using System.Text.Json;
using HotelPms.Domain.Entities;
using HotelPms.Domain.ValueObjects;
using HotelPms.Persistence.Context;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace HotelPms.Api.Tests.Endpoints.Guests;

[Collection("PostgreSQL integration tests")]
public class GetGuestTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task GetGuest_Successful()
    {
        var guest = new Guest(
            new Name("Jane", "Doe"),
            new ContactInfo(null, null, new EmailAddress("jane.doe@example.com")));
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
            db.Guests.Add(guest);
            await db.SaveChangesAsync();
        }

        using var client = CreateClient();
        using var response = await client.GetAsync($"/guests/{guest.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(guest.Id, body.GetProperty("id").GetGuid());

        var name = body.GetProperty("name");
        Assert.Equal(guest.Name.FirstName, name.GetProperty("firstName").GetString());
        Assert.Equal(guest.Name.LastName, name.GetProperty("lastName").GetString());

        var contactInfo = body.GetProperty("contactInfo");
        Assert.Equal(guest.ContactInfo.EmailAddress!.Value,
            contactInfo.GetProperty("emailAddress").GetProperty("value").GetString());
        Assert.Equal(JsonValueKind.Null, contactInfo.GetProperty("address").ValueKind);
        Assert.Equal(JsonValueKind.Null, contactInfo.GetProperty("phoneNumber").ValueKind);
        Assert.Equal(JsonValueKind.Null, body.GetProperty("membershipId").ValueKind);
    }

    [Fact]
    public async Task UnknownId_ReturnsNotFound()
    {
        var id = Guid.CreateVersion7();

        using var client = CreateClient();
        using var response = await client.GetAsync($"/guests/{id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal($"Guest {id} was not found.", body.GetProperty("message").GetString());
    }

    [Fact]
    public async Task EmptyId_ReturnsBadRequest()
    {
        using var client = CreateClient();
        using var response = await client.GetAsync($"/guests/{Guid.Empty}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEmpty(body.GetProperty("errors").GetProperty("Id").EnumerateArray());
    }

    private HttpClient CreateClient() =>
        fixture.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
}
