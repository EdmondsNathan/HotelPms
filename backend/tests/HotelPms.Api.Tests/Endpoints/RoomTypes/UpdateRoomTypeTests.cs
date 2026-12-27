using System.Data.Common;
using System.Net;
using System.Text;
using System.Text.Json;
using HotelPms.Domain.Entities;
using HotelPms.Persistence.Context;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace HotelPms.Api.Tests.Endpoints.RoomTypes;

[Collection("PostgreSQL integration tests")]
public class UpdateRoomTypeTests(PostgresTestFixture fixture)
{
    private const string UpdatedName = "Family Suite";
    private const string UpdatedDescription = "Two king beds";
    private const int UpdatedMaxOccupancy = 4;
    private static readonly WebApplicationFactoryClientOptions ClientOptions = new()
    {
        BaseAddress = new Uri("https://localhost")
    };

    [Fact]
    public async Task UpdateRoomType_Successful()
    {
        var roomType = await SeedRoomTypeAsync();
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/room-types/{roomType.Id}", new
        {
            name = UpdatedName,
            description = UpdatedDescription,
            maxOccupancy = UpdatedMaxOccupancy
        });

        await AssertUpdatedRoomTypeAsync(response, roomType, UpdatedName, UpdatedDescription, UpdatedMaxOccupancy);
    }

    [Theory]
    [InlineData("name")]
    [InlineData("description")]
    [InlineData("maxOccupancy")]
    public async Task MissingFields_Successful(string field)
    {
        var roomType = await SeedRoomTypeAsync();
        var request = new Dictionary<string, object>
        {
            ["name"] = UpdatedName,
            ["description"] = UpdatedDescription,
            ["maxOccupancy"] = UpdatedMaxOccupancy
        };
        request.Remove(field);
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/room-types/{roomType.Id}", request);

        await AssertUpdatedRoomTypeAsync(response, roomType,
            field == "name" ? roomType.Name : UpdatedName,
            field == "description" ? roomType.Description : UpdatedDescription,
            field == "maxOccupancy" ? roomType.MaxOccupancy : UpdatedMaxOccupancy);
    }

    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{"name":null,"description":null,"maxOccupancy":null}""")]
    public async Task EmptyChanges_Successful(string json)
    {
        var roomType = await SeedRoomTypeAsync();
        using var client = fixture.CreateClient(ClientOptions);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await client.PatchAsync($"/room-types/{roomType.Id}", content);

        await AssertUpdatedRoomTypeAsync(response, roomType,
            roomType.Name, roomType.Description, roomType.MaxOccupancy);
    }

    [Fact]
    public async Task NullFieldsWithOtherChanges_PreserveCurrentValues()
    {
        var roomType = await SeedRoomTypeAsync();
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/room-types/{roomType.Id}", new
        {
            name = (string?)null,
            description = UpdatedDescription,
            maxOccupancy = (int?)null
        });

        await AssertUpdatedRoomTypeAsync(response, roomType, roomType.Name, UpdatedDescription, roomType.MaxOccupancy);
    }

    [Theory]
    [InlineData("""{"name":""}""", "Name")]
    [InlineData("""{"name":" "}""", "Name")]
    [InlineData("""{"description":""}""", "Description")]
    [InlineData("""{"description":" "}""", "Description")]
    [InlineData("""{"maxOccupancy":0}""", "MaxOccupancy")]
    [InlineData("""{"maxOccupancy":-1}""", "MaxOccupancy")]
    [InlineData("""{"name":"New Name","maxOccupancy":0}""", "MaxOccupancy")]
    public async Task InvalidChanges_ReturnsBadRequest(string json, string field)
    {
        var roomType = await SeedRoomTypeAsync();
        using var client = fixture.CreateClient(ClientOptions);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await client.PatchAsync($"/room-types/{roomType.Id}", content);

        await AssertValidationErrorAsync(response, field);
        await AssertSavedRoomTypeAsync(roomType, roomType.Name, roomType.Description, roomType.MaxOccupancy);
    }

    [Theory]
    [InlineData("Name", RoomType.MaxNameLength)]
    [InlineData("Description", RoomType.MaxDescriptionLength)]
    public async Task ExcessiveLength_ReturnsBadRequest(string field, int maxLength)
    {
        var roomType = await SeedRoomTypeAsync();
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/room-types/{roomType.Id}",
            new Dictionary<string, string> { [field] = new string('X', maxLength + 1) });

        await AssertValidationErrorAsync(response, field);
        await AssertSavedRoomTypeAsync(roomType, roomType.Name, roomType.Description, roomType.MaxOccupancy);
    }

    [Fact]
    public async Task ConcurrentUpdates_PreserveBothChanges()
    {
        var roomType = await SeedRoomTypeAsync();
        var url = $"/room-types/{roomType.Id}";
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var cancellationToken = timeout.Token;
        var commitGate = new CommitGate();
        using var firstHost = fixture.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.ConfigureDbContext<HotelPmsDbContext>(options => options.AddInterceptors(commitGate))));
        using var firstClient = firstHost.CreateClient(ClientOptions);
        using var secondClient = fixture.CreateClient(ClientOptions);

        var firstUpdate = firstClient.PatchAsJsonAsync(url, new { name = UpdatedName }, cancellationToken);
        var secondUpdate = UpdateOccupancyAndDescriptionAsync();
        await Task.WhenAll(firstUpdate, secondUpdate, ReleaseWhenSecondUpdateIsBlockedAsync());
        using var firstResponse = await firstUpdate;
        using var secondResponse = await secondUpdate;

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        await AssertUpdatedRoomTypeAsync(secondResponse, roomType, UpdatedName, UpdatedDescription, UpdatedMaxOccupancy);

        async Task<HttpResponseMessage> UpdateOccupancyAndDescriptionAsync()
        {
            await commitGate.BackendPid.Task.WaitAsync(cancellationToken);
            return await secondClient.PatchAsJsonAsync(url,
                new { description = UpdatedDescription, maxOccupancy = UpdatedMaxOccupancy }, cancellationToken);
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

    [Fact]
    public async Task UnknownRoomType_ReturnsNotFound()
    {
        var id = Guid.CreateVersion7();
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/room-types/{id}", new { name = UpdatedName });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal($"Room Type {id} was not found.", body.GetProperty("message").GetString());
    }

    [Fact]
    public async Task EmptyRoomTypeId_ReturnsBadRequest()
    {
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/room-types/{Guid.Empty}", new { });
        await AssertValidationErrorAsync(response, "RoomTypeId");
    }

    [Fact]
    public async Task NonGuidRoomTypeId_ReturnsBadRequest()
    {
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync("/room-types/not-a-guid", new { });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<RoomType> SeedRoomTypeAsync()
    {
        var roomType = new RoomType(new Property("Test Hotel", new DateOnly(2026, 12, 19), "America/Chicago"), "King", "One king bed", 2);
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        db.RoomTypes.Add(roomType);
        await db.SaveChangesAsync();
        return roomType;
    }

    private async Task AssertUpdatedRoomTypeAsync(
        HttpResponseMessage response, RoomType original, string name, string description, int maxOccupancy)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(original.Id, body.GetProperty("id").GetGuid());
        Assert.Equal(original.PropertyId, body.GetProperty("propertyId").GetGuid());
        Assert.Equal(name, body.GetProperty("name").GetString());
        Assert.Equal(description, body.GetProperty("description").GetString());
        Assert.Equal(maxOccupancy, body.GetProperty("maxOccupancy").GetInt32());

        await AssertSavedRoomTypeAsync(original, name, description, maxOccupancy);
    }

    private async Task AssertSavedRoomTypeAsync(RoomType original, string name, string description, int maxOccupancy)
    {
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        var saved = await db.RoomTypes.SingleAsync(roomType => roomType.Id == original.Id);
        Assert.Equal(original.PropertyId, saved.PropertyId);
        Assert.Equal(name, saved.Name);
        Assert.Equal(description, saved.Description);
        Assert.Equal(maxOccupancy, saved.MaxOccupancy);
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
