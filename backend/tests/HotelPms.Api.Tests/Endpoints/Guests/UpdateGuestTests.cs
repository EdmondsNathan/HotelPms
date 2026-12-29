using System.Data.Common;
using System.Net;
using System.Text;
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

namespace HotelPms.Api.Tests.Endpoints.Guests;

[Collection("PostgreSQL integration tests")]
public class UpdateGuestTests(PostgresTestFixture fixture)
{
    private static readonly Name UpdatedName = new("Janet", "Smith");
    private static readonly ContactInfo UpdatedContactInfo = new(
        new Address("456 Oak Street", "Apt 3", "Boston", "MA", "02108", "US"),
        new PhoneNumber("+16175550123"),
        new EmailAddress("janet.smith@example.com"));
    private static readonly WebApplicationFactoryClientOptions ClientOptions = new()
    {
        BaseAddress = new Uri("https://localhost")
    };

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task UpdateGuest_Successful(bool hasMembership)
    {
        var guest = await SeedGuestAsync(hasMembership);
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/guests/{guest.Id}", new
        {
            name = UpdatedName,
            contactInfo = CreateContactInfoRequest(UpdatedContactInfo)
        });

        await AssertUpdatedGuestAsync(response, guest, UpdatedName, UpdatedContactInfo);
    }

    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{"name":null,"contactInfo":null}""")]
    public async Task EmptyChanges_Successful(string json)
    {
        var guest = await SeedGuestAsync();
        using var client = fixture.CreateClient(ClientOptions);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await client.PatchAsync($"/guests/{guest.Id}", content);

        await AssertUpdatedGuestAsync(response, guest, guest.Name, guest.ContactInfo);
        await AssertUnchangedAsync(guest);
    }

    [Theory]
    [InlineData("name")]
    [InlineData("contactInfo")]
    public async Task MissingFields_Successful(string jsonField)
    {
        var guest = await SeedGuestAsync();
        var request = new Dictionary<string, object>
        {
            ["name"] = UpdatedName,
            ["contactInfo"] = CreateContactInfoRequest(UpdatedContactInfo)
        };
        request.Remove(jsonField);

        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/guests/{guest.Id}", request);

        await AssertUpdatedGuestAsync(response, guest,
            jsonField == "name" ? guest.Name : UpdatedName,
            jsonField == "contactInfo" ? guest.ContactInfo : UpdatedContactInfo);
    }

    [Theory]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, true)]
    public async Task ReplaceContactMethods_Successful(bool includeAddress, bool includePhone, bool includeEmail)
    {
        var guest = await SeedGuestAsync();
        var contactInfo = new ContactInfo(
            includeAddress ? UpdatedContactInfo.Address : null,
            includePhone ? UpdatedContactInfo.PhoneNumber : null,
            includeEmail ? UpdatedContactInfo.EmailAddress : null);
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/guests/{guest.Id}", new
        {
            contactInfo = CreateContactInfoRequest(contactInfo)
        });

        await AssertUpdatedGuestAsync(response, guest, guest.Name, contactInfo);
    }

    [Fact]
    public async Task ConcurrentUpdates_PreserveBothChanges()
    {
        var guest = await SeedGuestAsync();
        var url = $"/guests/{guest.Id}";
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var cancellationToken = timeout.Token;
        var commitGate = new CommitGate();
        using var firstHost = fixture.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.ConfigureDbContext<HotelPmsDbContext>(options => options.AddInterceptors(commitGate))));
        using var firstClient = firstHost.CreateClient(ClientOptions);
        using var secondClient = fixture.CreateClient(ClientOptions);

        var firstUpdate = firstClient.PatchAsJsonAsync(url, new { name = UpdatedName }, cancellationToken);
        var secondUpdate = UpdateContactInfoAsync();
        await Task.WhenAll(firstUpdate, secondUpdate, ReleaseWhenSecondUpdateIsBlockedAsync());
        using var firstResponse = await firstUpdate;
        using var secondResponse = await secondUpdate;
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        await AssertUpdatedGuestAsync(secondResponse, guest, UpdatedName, UpdatedContactInfo);

        async Task<HttpResponseMessage> UpdateContactInfoAsync()
        {
            await commitGate.BackendPid.Task.WaitAsync(cancellationToken);
            return await secondClient.PatchAsJsonAsync(url,
                new { contactInfo = CreateContactInfoRequest(UpdatedContactInfo) }, cancellationToken);
        }

        async Task ReleaseWhenSecondUpdateIsBlockedAsync()
        {
            try
            {
                var firstPid = await commitGate.BackendPid.Task.WaitAsync(cancellationToken);
                await using var scope = fixture.Services.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();

                // Wait for PostgreSQL to confirm that the second PATCH is blocked by the first.
                while (!await db.Database.SqlQuery<bool>($"""
                    SELECT EXISTS (
                        SELECT 1 FROM pg_stat_activity
                        WHERE datname = current_database() AND query LIKE '%FOR UPDATE%'
                        AND {firstPid} = ANY(pg_blocking_pids(pid))
                    ) AS "Value"
                    """).SingleAsync(cancellationToken))
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(25), cancellationToken);
                }
            }
            finally
            {
                commitGate.Release.TrySetResult();
            }
        }
    }

    [Theory]
    [InlineData("""{"name":{"firstName":"","lastName":"Smith"}}""", "name.firstName")]
    [InlineData("""{"name":{"firstName":"Janet","lastName":" "}}""", "name.lastName")]
    [InlineData("""{"contactInfo":{}}""", "contactInfo")]
    [InlineData("""{"contactInfo":{"emailAddress":"invalid-email"}}""", "contactInfo.emailAddress")]
    [InlineData("""{"contactInfo":{"emailAddress":"janet@example.com","phoneNumber":" "}}""", "contactInfo.phoneNumber")]
    [InlineData("""{"contactInfo":{"phoneNumber":"123456789012345678901"}}""", "contactInfo.phoneNumber")]
    [InlineData("""{"contactInfo":{"address":{"line1":"","city":"Boston","country":"US"}}}""", "contactInfo.address.line1")]
    [InlineData("""{"contactInfo":{"address":{"line1":"456 Oak Street","city":"","country":"US"}}}""", "contactInfo.address.city")]
    [InlineData("""{"contactInfo":{"address":{"line1":"456 Oak Street","city":"Boston","country":""}}}""", "contactInfo.address.country")]
    [InlineData("""{"name":{"firstName":"Janet","lastName":"Smith"},"contactInfo":{}}""", "contactInfo")]
    public async Task InvalidChanges_ValidationError(string json, string property)
    {
        var guest = await SeedGuestAsync();
        using var client = fixture.CreateClient(ClientOptions);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await client.PatchAsync($"/guests/{guest.Id}", content);

        await AssertValidationErrorAsync(response, property);
        await AssertUnchangedAsync(guest);
    }

    [Fact]
    public async Task IncompleteName_BadRequest()
    {
        var guest = await SeedGuestAsync();
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/guests/{guest.Id}", new
        {
            name = new { firstName = "Janet" }
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await AssertUnchangedAsync(guest);
    }

    [Fact]
    public async Task UnknownGuestId_NotFound()
    {
        var id = Guid.CreateVersion7();
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/guests/{id}", new { });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal($"Guest {id} was not found.", body.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task InvalidRoute_NotFound()
    {
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/guests/{Guid.CreateVersion7()}/extra", new { });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task NonGuidGuestId_BadRequest()
    {
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync("/guests/not-a-guid", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task EmptyGuestId_ValidationError()
    {
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/guests/{Guid.Empty}", new { });

        await AssertValidationErrorAsync(response, "guestId");
    }

    private async Task<Guest> SeedGuestAsync(bool hasMembership = false)
    {
        var guest = new Guest(
            new Name("Jane", "Doe"),
            new ContactInfo(
                new Address("123 Main Street", null, "Chicago", "IL", "60601", "US"),
                new PhoneNumber("+13125550123"),
                new EmailAddress("jane.doe@example.com")));
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        db.Guests.Add(guest);
        if (hasMembership)
        {
            db.Memberships.Add(new Membership(MembershipTier.Gold, guest));
        }

        await db.SaveChangesAsync();
        return guest;
    }

    private static object CreateContactInfoRequest(ContactInfo contactInfo) => new
    {
        address = contactInfo.Address,
        phoneNumber = contactInfo.PhoneNumber?.Value,
        emailAddress = contactInfo.EmailAddress?.Value
    };

    private async Task<Guest> LoadGuestAsync(Guid id)
    {
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        return await db.Guests.AsNoTracking().SingleAsync(guest => guest.Id == id);
    }

    private async Task AssertUpdatedGuestAsync(
        HttpResponseMessage response, Guest original, Name name, ContactInfo contactInfo)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(original.Id, body.GetProperty("id").GetGuid());
        var responseName = body.GetProperty("name");
        Assert.Equal(name.FirstName, responseName.GetProperty("firstName").GetString());
        Assert.Equal(name.LastName, responseName.GetProperty("lastName").GetString());
        var responseContactInfo = body.GetProperty("contactInfo");
        Assert.Equal(contactInfo.Address, responseContactInfo.GetProperty("address").Deserialize<Address>(
            new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        Assert.Equal(contactInfo.PhoneNumber?.Value, ReadContactValue(responseContactInfo, "phoneNumber"));
        Assert.Equal(contactInfo.EmailAddress?.Value, ReadContactValue(responseContactInfo, "emailAddress"));
        Assert.Equal(original.Membership?.Id, body.GetProperty("membershipId").Deserialize<Guid?>());

        var saved = await LoadGuestAsync(original.Id);
        Assert.Equal(name, saved.Name);
        Assert.Equal(contactInfo, saved.ContactInfo);
        Assert.Equal(original.Membership?.Id, saved.Membership?.Id);
        Assert.Equal(original.Membership?.MembershipTier, saved.Membership?.MembershipTier);
    }

    private static string? ReadContactValue(JsonElement contactInfo, string property)
    {
        var value = contactInfo.GetProperty(property);
        return value.ValueKind == JsonValueKind.Null ? null : value.GetProperty("value").GetString();
    }

    private async Task AssertUnchangedAsync(Guest original)
    {
        var saved = await LoadGuestAsync(original.Id);
        Assert.Equal(original.Name, saved.Name);
        Assert.Equal(original.ContactInfo, saved.ContactInfo);
        Assert.Equal(original.Membership?.Id, saved.Membership?.Id);
    }

    private static async Task AssertValidationErrorAsync(HttpResponseMessage response, string property)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEmpty(body.GetProperty("errors").GetProperty(property).EnumerateArray());
    }

    private sealed class CommitGate : DbTransactionInterceptor
    {
        public TaskCompletionSource<int> BackendPid { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override async ValueTask<InterceptionResult> TransactionCommittingAsync(
            DbTransaction transaction,
            TransactionEventData eventData,
            InterceptionResult result,
            CancellationToken cancellationToken = default)
        {
            BackendPid.TrySetResult(((NpgsqlConnection)transaction.Connection!).ProcessID);
            await Release.Task.WaitAsync(cancellationToken);
            return result;
        }
    }
}
