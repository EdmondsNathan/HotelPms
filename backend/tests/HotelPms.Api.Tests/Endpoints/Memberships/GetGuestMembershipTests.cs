using System.Net;
using System.Text.Json;
using HotelPms.Domain.Entities;
using HotelPms.Domain.Enums;
using HotelPms.Domain.ValueObjects;
using HotelPms.Persistence.Context;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace HotelPms.Api.Tests.Endpoints.Memberships;

[Collection("PostgreSQL integration tests")]
public class GetGuestMembershipTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task GetGuestMembership_Successful()
    {
        var guest = new Guest(
            new Name("Jane", "Doe"),
            new ContactInfo(null, null, new EmailAddress("jane.membership@example.com")));
        var membership = new Membership(MembershipTier.Gold, guest);
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
            db.Memberships.Add(membership);
            await db.SaveChangesAsync();
        }

        using var client = CreateClient();
        using var response = await client.GetAsync($"/guests/{guest.Id}/membership");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(membership.Id, body.GetProperty("id").GetGuid());
        Assert.Equal(membership.MembershipTier.ToString(), body.GetProperty("membershipTier").GetString());
        Assert.Equal(guest.Id, body.GetProperty("guestId").GetGuid());
    }

    [Fact]
    public async Task GuestWithoutMembership_ReturnsNotFound()
    {
        var guest = new Guest(
            new Name("John", "Doe"),
            new ContactInfo(null, null, new EmailAddress("john.membership@example.com")));
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
            db.Guests.Add(guest);
            await db.SaveChangesAsync();
        }

        using var client = CreateClient();
        using var response = await client.GetAsync($"/guests/{guest.Id}/membership");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UnknownId_ReturnsNotFound()
    {
        var id = Guid.CreateVersion7();

        using var client = CreateClient();
        using var response = await client.GetAsync($"/guests/{id}/membership");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal($"Membership for guest {id} was not found.", body.GetProperty("message").GetString());
    }

    [Fact]
    public async Task EmptyId_ReturnsBadRequest()
    {
        using var client = CreateClient();
        using var response = await client.GetAsync($"/guests/{Guid.Empty}/membership");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEmpty(body.GetProperty("errors").GetProperty("Id").EnumerateArray());
    }

    [Fact]
    public async Task NotAGuid_ReturnsBadRequest()
    {
        using var client = CreateClient();
        using var response = await client.GetAsync("/guests/not-a-guid/membership");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private HttpClient CreateClient() =>
        fixture.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
}
