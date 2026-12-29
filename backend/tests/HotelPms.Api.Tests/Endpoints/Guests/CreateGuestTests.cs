using System.Net;
using System.Text.Json;
using HotelPms.Domain.ValueObjects;
using HotelPms.Persistence.Context;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HotelPms.Api.Tests.Endpoints.Guests;

[Collection("PostgreSQL integration tests")]
public class CreateGuestTests(PostgresTestFixture fixture)
{
    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, true)]
    public async Task PostGuests_Successful(bool includeAddress, bool includePhone, bool includeEmail)
    {
        var address = includeAddress
            ? new Address("123 Main Street", "Apt 2", "Chicago", "IL", "60601", "US")
            : null;
        var phoneNumber = includePhone ? "+13125550123" : null;
        var emailAddress = includeEmail ? "jane.doe@example.com" : null;

        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync("/guests", new
        {
            name = new { firstName = "Jane", lastName = "Doe" },
            contactInfo = new { address, phoneNumber, emailAddress }
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = body.GetProperty("id").GetGuid();
        Assert.NotEqual(Guid.Empty, id);
        Assert.Equal($"/guests/{id}", response.Headers.Location?.OriginalString);

        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        var guest = await db.Guests.SingleAsync(guest => guest.Id == id);

        Assert.Equal(new Name("Jane", "Doe"), guest.Name);
        Assert.Equal(address, guest.ContactInfo.Address);
        Assert.Equal(phoneNumber, guest.ContactInfo.PhoneNumber?.Value);
        Assert.Equal(emailAddress, guest.ContactInfo.EmailAddress?.Value);
        Assert.Null(guest.Membership);
    }

    [Fact]
    public async Task ContactAndNameLengthsAreValidatedAfterTrimming()
    {
        var firstName = new string('A', Name.MaxLength);
        var phoneNumber = new string('1', PhoneNumber.MaxLength);
        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync("/guests", new
        {
            name = new { firstName = $" {firstName} ", lastName = " Doe " },
            contactInfo = new { phoneNumber = $" {phoneNumber} ", emailAddress = " jane@example.com " }
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        var id = body.GetProperty("id").GetGuid();
        var guest = await db.Guests.SingleAsync(guest => guest.Id == id);
        Assert.Equal(firstName, guest.Name.FirstName);
        Assert.Equal(phoneNumber, guest.ContactInfo.PhoneNumber?.Value);
        Assert.Equal("jane@example.com", guest.ContactInfo.EmailAddress?.Value);
    }

    [Theory]
    [InlineData("name")]
    [InlineData("contactInfo")]
    public async Task MissingField_ReturnsBadRequest(string jsonField)
    {
        var request = new Dictionary<string, object>
        {
            ["name"] = new { firstName = "Jane", lastName = "Doe" },
            ["contactInfo"] = new { emailAddress = "jane.doe@example.com" }
        };
        Assert.True(request.Remove(jsonField));

        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync("/guests", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("firstName", "name.firstName")]
    [InlineData("lastName", "name.lastName")]
    public async Task EmptyName_ReturnsBadRequest(string jsonField, string errorKey)
    {
        var name = new Dictionary<string, string>
        {
            ["firstName"] = "Jane",
            ["lastName"] = "Doe"
        };
        name[jsonField] = "";

        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync("/guests", new
        {
            name,
            contactInfo = new { emailAddress = "jane.doe@example.com" }
        });

        await AssertValidationErrorAsync(response, errorKey);
    }

    [Fact]
    public async Task NoContactMethods_ReturnsBadRequest()
    {
        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync("/guests", new
        {
            name = new { firstName = "Jane", lastName = "Doe" },
            contactInfo = new { }
        });

        await AssertValidationErrorAsync(response, "contactInfo");
    }

    [Theory]
    [InlineData("emailAddress", "invalid-email", "contactInfo.emailAddress")]
    [InlineData("emailAddress", "", "contactInfo.emailAddress")]
    [InlineData("phoneNumber", "", "contactInfo.phoneNumber")]
    [InlineData("phoneNumber", "123456789012345678901", "contactInfo.phoneNumber")]
    public async Task InvalidContactMethod_ReturnsBadRequest(string jsonField, string value, string errorKey)
    {
        var contactInfo = new Dictionary<string, string>
        {
            ["emailAddress"] = "jane.doe@example.com",
            ["phoneNumber"] = "+13125550123"
        };
        contactInfo[jsonField] = value;

        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync("/guests", new
        {
            name = new { firstName = "Jane", lastName = "Doe" },
            contactInfo
        });

        await AssertValidationErrorAsync(response, errorKey);
    }

    [Theory]
    [InlineData("line1", "contactInfo.address.line1")]
    [InlineData("city", "contactInfo.address.city")]
    [InlineData("country", "contactInfo.address.country")]
    public async Task EmptyAddressField_ReturnsBadRequest(string jsonField, string errorKey)
    {
        var address = new Dictionary<string, string>
        {
            ["line1"] = "123 Main Street",
            ["city"] = "Chicago",
            ["country"] = "US"
        };
        address[jsonField] = "";

        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync("/guests", new
        {
            name = new { firstName = "Jane", lastName = "Doe" },
            contactInfo = new { address }
        });

        await AssertValidationErrorAsync(response, errorKey);
    }

    private static async Task AssertValidationErrorAsync(HttpResponseMessage response, string errorKey)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(
            body.GetProperty("errors").TryGetProperty(errorKey, out var errors),
            $"Expected a validation error for {errorKey}.");
        Assert.NotEmpty(errors.EnumerateArray());
    }

    private HttpClient CreateClient() =>
        fixture.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
}
