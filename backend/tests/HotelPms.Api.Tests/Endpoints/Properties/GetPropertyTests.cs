using System.Net;
using System.Text.Json;
using HotelPms.Domain.Entities;
using HotelPms.Persistence.Context;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace HotelPms.Api.Tests.Endpoints.Properties;

[Collection("PostgreSQL integration tests")]
public class GetPropertyTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task GetProperty_Successful()
    {
        var property = new Property("Test Hotel");
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
            db.Properties.Add(property);
            await db.SaveChangesAsync();
        }

        using var client = CreateClient();
        using var response = await client.GetAsync($"/properties/{property.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(property.Id, body.GetProperty("id").GetGuid());
        Assert.Equal(property.Name, body.GetProperty("name").GetString());
    }

    [Fact]
    public async Task UnknownId_ReturnsNotFound()
    {
        var id = Guid.CreateVersion7();

        using var client = CreateClient();
        using var response = await client.GetAsync($"/properties/{id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal($"Property {id} was not found.", body.GetProperty("message").GetString());
    }

    [Fact]
    public async Task EmptyId_ReturnsBadRequest()
    {
        using var client = CreateClient();
        using var response = await client.GetAsync($"/properties/{Guid.Empty}");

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
