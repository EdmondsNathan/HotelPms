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
public class GetMembershipTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task GetMembership_Successful()
    {
        var guest = new Guest(
            new Name("Jane", "Doe"),
            new ContactInfo(null, null, new EmailAddress("jane.doe@example.com")));
        var membership = new Membership(MembershipTier.Gold, guest);
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
            db.Memberships.Add(membership);
            await db.SaveChangesAsync();
        }

        using var client = CreateClient();
        using var response = await client.GetAsync($"/memberships/{membership.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(membership.Id, body.GetProperty("id").GetGuid());
        Assert.Equal(membership.MembershipTier.ToString(), body.GetProperty("membershipTier").GetString());
        Assert.Equal(guest.Id, body.GetProperty("guestId").GetGuid());
    }

    [Fact]
    public async Task UnknownId_ReturnsNotFound()
    {
        var id = Guid.CreateVersion7();

        using var client = CreateClient();
        using var response = await client.GetAsync($"/memberships/{id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal($"Membership {id} was not found.", body.GetProperty("message").GetString());
    }

    [Fact]
    public async Task EmptyId_ReturnsBadRequest()
    {
        using var client = CreateClient();
        using var response = await client.GetAsync($"/memberships/{Guid.Empty}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEmpty(body.GetProperty("errors").GetProperty("Id").EnumerateArray());
    }

    [Fact]
    public async Task NotAGuid_ReturnsBadRequest()
    {
        using var client = CreateClient();
        using var response = await client.GetAsync("/memberships/not-a-guid");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private HttpClient CreateClient() =>
        fixture.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
}
