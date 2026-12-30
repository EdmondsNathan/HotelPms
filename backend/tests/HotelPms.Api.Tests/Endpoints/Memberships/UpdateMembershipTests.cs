using System.Net;
using System.Text;
using System.Text.Json;
using HotelPms.Domain.Entities;
using HotelPms.Domain.Enums;
using HotelPms.Domain.ValueObjects;
using HotelPms.Persistence.Context;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HotelPms.Api.Tests.Endpoints.Memberships;

[Collection("PostgreSQL integration tests")]
public class UpdateMembershipTests(PostgresTestFixture fixture)
{
    [Theory]
    [InlineData(MembershipTier.Silver)]
    [InlineData(MembershipTier.Gold)]
    [InlineData(MembershipTier.Diamond)]
    public async Task UpdateMembership_Successful(MembershipTier membershipTier)
    {
        var membership = await SeedMembershipAsync();
        using var client = CreateClient();
        using var response = await client.PatchAsJsonAsync($"/memberships/{membership.Id}", new
        {
            membershipTier = membershipTier.ToString()
        });

        await AssertUpdatedMembershipAsync(response, membership, membershipTier);
    }

    [Fact]
    public async Task UnknownMembershipTierName_ReturnsBadRequest()
    {
        var membership = await SeedMembershipAsync();
        using var client = CreateClient();
        using var response = await client.PatchAsJsonAsync(
            $"/memberships/{membership.Id}", new { membershipTier = "Unknown" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"membershipTier":null}""")]
    public async Task EmptyChanges_Successful(string json)
    {
        var membership = await SeedMembershipAsync();
        using var client = CreateClient();
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await client.PatchAsync($"/memberships/{membership.Id}", content);

        await AssertUpdatedMembershipAsync(response, membership, membership.MembershipTier);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(99)]
    public async Task InvalidMembershipTier_ReturnsBadRequest(int membershipTier)
    {
        var membership = await SeedMembershipAsync();
        using var client = CreateClient();
        using var response = await client.PatchAsJsonAsync($"/memberships/{membership.Id}", new
        {
            membershipTier
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEmpty(body.GetProperty("errors").GetProperty("membershipTier").EnumerateArray());

        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        var saved = await db.Memberships.SingleAsync(m => m.Id == membership.Id);
        Assert.Equal(membership.MembershipTier, saved.MembershipTier);
    }

    [Fact]
    public async Task UnknownId_ReturnsNotFound()
    {
        var id = Guid.CreateVersion7();
        using var client = CreateClient();
        using var response = await client.PatchAsJsonAsync($"/memberships/{id}", new
        {
            membershipTier = MembershipTier.Diamond
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal($"Membership {id} was not found.", body.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task EmptyId_ReturnsBadRequest()
    {
        using var client = CreateClient();
        using var response = await client.PatchAsJsonAsync($"/memberships/{Guid.Empty}", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEmpty(body.GetProperty("errors").GetProperty("membershipId").EnumerateArray());
    }

    [Fact]
    public async Task NotAGuid_ReturnsBadRequest()
    {
        using var client = CreateClient();
        using var response = await client.PatchAsJsonAsync("/memberships/not-a-guid", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<Membership> SeedMembershipAsync()
    {
        var guest = new Guest(
            new Name("Jane", "Doe"),
            new ContactInfo(null, null, new EmailAddress("jane.update.membership@example.com")));
        var membership = new Membership(MembershipTier.Gold, guest);
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        db.Memberships.Add(membership);
        await db.SaveChangesAsync();
        return membership;
    }

    private async Task AssertUpdatedMembershipAsync(
        HttpResponseMessage response, Membership original, MembershipTier membershipTier)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(original.Id, body.GetProperty("id").GetGuid());
        Assert.Equal(original.MembershipNumber, body.GetProperty("membershipNumber").GetString());
        Assert.Equal(original.GuestId, body.GetProperty("guestId").GetGuid());
        Assert.Equal(membershipTier.ToString(), body.GetProperty("membershipTier").GetString());

        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        var saved = await db.Memberships.SingleAsync(membership => membership.Id == original.Id);
        Assert.Equal(original.GuestId, saved.GuestId);
        Assert.Equal(original.MembershipNumber, saved.MembershipNumber);
        Assert.Equal(membershipTier, saved.MembershipTier);
    }

    private HttpClient CreateClient() =>
        fixture.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
}
