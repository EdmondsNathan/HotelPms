using System.Net;
using System.Text.Json;
using HotelPms.Domain.Entities;
using HotelPms.Domain.Enums;
using HotelPms.Domain.ValueObjects;
using HotelPms.Persistence.Context;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace HotelPms.Api.Tests.Endpoints.Memberships;

[Collection("PostgreSQL integration tests")]
public class CreateMembershipTests(PostgresTestFixture fixture)
{
    [Theory]
    [InlineData(MembershipTier.Silver)]
    [InlineData(MembershipTier.Gold)]
    [InlineData(MembershipTier.Diamond)]
    public async Task CreateMembership_Successful(MembershipTier membershipTier)
    {
        var guestId = await CreateGuestAsync();
        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync($"/guests/{guestId}/membership", new
        {
            membershipTier = membershipTier.ToString()
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = body.GetProperty("id").GetGuid();
        Assert.NotEqual(Guid.Empty, id);
        Assert.Equal($"/memberships/{id}", response.Headers.Location?.OriginalString);

        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        var membership = await db.Memberships.SingleAsync(membership => membership.Id == id);
        Assert.Equal(guestId, membership.GuestId);
        Assert.Equal(membershipTier, membership.MembershipTier);
        Assert.Matches("^M[0-9]{6,19}$", membership.MembershipNumber);
        Assert.Equal(membership.MembershipNumber, body.GetProperty("membershipNumber").GetString());
    }

    [Fact]
    public async Task UnknownMembershipTierName_ReturnsBadRequest()
    {
        var guestId = await CreateGuestAsync();
        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync(
            $"/guests/{guestId}/membership", new { membershipTier = "Unknown" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UnknownGuest_ReturnsNotFound()
    {
        var guestId = Guid.CreateVersion7();
        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync($"/guests/{guestId}/membership", new
        {
            membershipTier = MembershipTier.Gold
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GuestAlreadyHasMembership_ReturnsConflict()
    {
        var guestId = await CreateGuestAsync();
        using var client = CreateClient();
        using var first = await client.PostAsJsonAsync($"/guests/{guestId}/membership", new
        {
            membershipTier = MembershipTier.Silver
        });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        using var second = await client.PostAsJsonAsync($"/guests/{guestId}/membership", new
        {
            membershipTier = MembershipTier.Gold
        });
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);

        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        var membership = await db.Memberships.SingleAsync(membership => membership.GuestId == guestId);
        Assert.Equal(MembershipTier.Silver, membership.MembershipTier);
    }

    [Fact]
    public async Task ConcurrentCreates_OnlyOneSucceeds()
    {
        var guestId = await CreateGuestAsync();
        using var client = CreateClient();
        var route = $"/guests/{guestId}/membership";

        var responses = await Task.WhenAll(
            client.PostAsJsonAsync(route, new { membershipTier = MembershipTier.Silver }),
            client.PostAsJsonAsync(route, new { membershipTier = MembershipTier.Gold }));
        using var first = responses[0];
        using var second = responses[1];

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Conflict);

        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        Assert.Equal(1, await db.Memberships.CountAsync(membership => membership.GuestId == guestId));
    }

    [Theory]
    [InlineData("IX_Memberships_GuestId", HttpStatusCode.Conflict)]
    [InlineData("SomeOtherUniqueIndex", HttpStatusCode.InternalServerError)]
    public async Task OnlyGuestMembershipIndexViolationIsTranslated(
        string constraintName, HttpStatusCode expectedStatus)
    {
        var guestId = await CreateGuestAsync();
        await using var app = fixture.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.ConfigureDbContext<HotelPmsDbContext>(options =>
                options.AddInterceptors(new MembershipUniqueViolation(constraintName)))));
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
        using var response = await client.PostAsJsonAsync(
            $"/guests/{guestId}/membership", new { membershipTier = MembershipTier.Gold });

        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        if (expectedStatus == HttpStatusCode.Conflict)
        {
            Assert.Equal("guest_already_has_membership", body.GetProperty("code").GetString());
        }
        else
        {
            Assert.Equal("internal_error", body.GetProperty("code").GetString());
            Assert.False(body.TryGetProperty("detail", out var detail) &&
                detail.ToString().Contains(constraintName, StringComparison.Ordinal));
        }

        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        Assert.False(await db.Memberships.AnyAsync(membership => membership.GuestId == guestId));
    }

    [Fact]
    public async Task EmptyGuestId_ReturnsBadRequest()
    {
        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync($"/guests/{Guid.Empty}/membership", new
        {
            membershipTier = MembershipTier.Gold
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEmpty(body.GetProperty("errors").GetProperty("guestId").EnumerateArray());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(99)]
    public async Task InvalidMembershipTier_ReturnsBadRequest(int membershipTier)
    {
        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync($"/guests/{Guid.CreateVersion7()}/membership", new
        {
            membershipTier
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEmpty(body.GetProperty("errors").GetProperty("membershipTier").EnumerateArray());
    }

    [Fact]
    public async Task MissingMembershipTier_ReturnsBadRequest()
    {
        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync($"/guests/{Guid.CreateVersion7()}/membership", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<Guid> CreateGuestAsync()
    {
        var guest = new Guest(
            new Name("Jane", "Doe"),
            new ContactInfo(null, null, new EmailAddress("jane.create.membership@example.com")));
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        db.Guests.Add(guest);
        await db.SaveChangesAsync();
        return guest.Id;
    }

    private HttpClient CreateClient() =>
        fixture.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

    private sealed class MembershipUniqueViolation(string constraintName) : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (eventData.Context!.ChangeTracker.Entries<Membership>()
                .Any(entry => entry.State == EntityState.Added))
            {
                throw new DbUpdateException("Test membership insert failure", new PostgresException(
                    "Test unique violation", "ERROR", "ERROR", PostgresErrorCodes.UniqueViolation,
                    constraintName: constraintName));
            }

            return ValueTask.FromResult(result);
        }
    }
}
