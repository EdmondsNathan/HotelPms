using System.Net;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace HotelPms.Api.Tests;

public sealed class ApiBindingTests
{
    [Theory]
    [InlineData("/guests/not-a-guid", HttpStatusCode.BadRequest)]
    [InlineData("/properties/10000000-0000-0000-0000-000000000001/reservations?StartDate=bad&EndDate=2026-12-28",
        HttpStatusCode.BadRequest)]
    [InlineData("/no-such-route", HttpStatusCode.NotFound)]
    public async Task InvalidRouteAndQueryValuesUseFrameworkStatus(string path, HttpStatusCode expectedStatus)
    {
        await using var app = CreateApp();
        using var client = app.CreateClient();
        using var response = await client.GetAsync(path);

        Assert.Equal(expectedStatus, response.StatusCode);
    }

    [Fact]
    public async Task MalformedJsonReturnsBadRequest()
    {
        await using var app = CreateApp();
        using var client = app.CreateClient();
        using var malformed = new StringContent("{", Encoding.UTF8, "application/json");
        using var response = await client.PostAsync("/guests", malformed);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static WebApplicationFactory<Program> CreateApp() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Database:ApplyMigrations"] = "false",
                    ["Database:SeedDemoData"] = "false",
                    ["HttpsRedirection:Enabled"] = "false"
                })));
}
