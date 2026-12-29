using System.Data.Common;
using System.Net;
using System.Text;
using System.Text.Json;
using HotelPms.Domain.Entities;
using HotelPms.Domain.Enums;
using HotelPms.Persistence.Context;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace HotelPms.Api.Tests.Endpoints.Rooms;

[Collection("PostgreSQL integration tests")]
public class UpdateRoomTests(PostgresTestFixture fixture)
{
    private const string UpdatedNumber = "202B";
    private const HousekeepingStatus UpdatedStatus = HousekeepingStatus.Dirty;
    private static readonly WebApplicationFactoryClientOptions ClientOptions = new()
    {
        BaseAddress = new Uri("https://localhost")
    };

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task UpdateRoom_Successful(bool useMaximumLength)
    {
        var room = await SeedRoomAsync();
        var roomNumber = useMaximumLength ? new string('2', Room.MaxRoomNumberLength) : UpdatedNumber;
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/rooms/{room.Id}", new
        {
            roomNumber = $"  {roomNumber}  ",
            housekeepingStatus = UpdatedStatus.ToString()
        });

        await AssertUpdatedRoomAsync(response, room, roomNumber, UpdatedStatus);
    }

    [Fact]
    public async Task UnknownHousekeepingStatusName_ReturnsBadRequest()
    {
        var room = await SeedRoomAsync();
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync(
            $"/rooms/{room.Id}", new { housekeepingStatus = "Unknown" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await AssertSavedRoomAsync(room, room.RoomNumber, room.HousekeepingStatus);
    }

    [Theory]
    [InlineData("roomNumber")]
    [InlineData("housekeepingStatus")]
    public async Task MissingFields_Successful(string field)
    {
        var room = await SeedRoomAsync();
        var request = new Dictionary<string, object>
        {
            ["roomNumber"] = UpdatedNumber,
            ["housekeepingStatus"] = UpdatedStatus
        };
        request.Remove(field);

        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/rooms/{room.Id}", request);

        await AssertUpdatedRoomAsync(response, room,
            field == "roomNumber" ? room.RoomNumber : UpdatedNumber,
            field == "housekeepingStatus" ? room.HousekeepingStatus : UpdatedStatus);
    }

    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{"roomNumber":null,"housekeepingStatus":null}""")]
    public async Task EmptyChanges_Successful(string json)
    {
        var room = await SeedRoomAsync();
        using var client = fixture.CreateClient(ClientOptions);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await client.PatchAsync($"/rooms/{room.Id}", content);

        await AssertUpdatedRoomAsync(response, room, room.RoomNumber, room.HousekeepingStatus);
    }

    [Fact]
    public async Task NullRoomNumberWithStatusChange_PreservesCurrentNumber()
    {
        var room = await SeedRoomAsync();
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/rooms/{room.Id}", new
        {
            roomNumber = (string?)null,
            housekeepingStatus = UpdatedStatus
        });

        await AssertUpdatedRoomAsync(response, room, room.RoomNumber, UpdatedStatus);
    }

    [Theory]
    [InlineData("""{"roomNumber":""}""", "roomNumber")]
    [InlineData("""{"roomNumber":" "}""", "roomNumber")]
    [InlineData("""{"housekeepingStatus":0}""", "housekeepingStatus")]
    [InlineData("""{"housekeepingStatus":99}""", "housekeepingStatus")]
    [InlineData("""{"roomNumber":"202B","housekeepingStatus":99}""", "housekeepingStatus")]
    public async Task InvalidChanges_ReturnsBadRequest(string json, string field)
    {
        var room = await SeedRoomAsync();
        using var client = fixture.CreateClient(ClientOptions);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await client.PatchAsync($"/rooms/{room.Id}", content);

        await AssertValidationErrorAsync(response, field);
        await AssertSavedRoomAsync(room, room.RoomNumber, room.HousekeepingStatus);
    }

    [Fact]
    public async Task ExcessiveRoomNumberLength_ReturnsBadRequest()
    {
        var room = await SeedRoomAsync();
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/rooms/{room.Id}", new
        {
            roomNumber = new string('2', Room.MaxRoomNumberLength + 1)
        });

        await AssertValidationErrorAsync(response, "roomNumber");
        await AssertSavedRoomAsync(room, room.RoomNumber, room.HousekeepingStatus);
    }

    [Fact]
    public async Task DuplicateRoomNumberAtSameProperty_ReturnsConflict()
    {
        var (first, second) = await SeedRoomsAsync();
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/rooms/{first.Id}", new
        {
            roomNumber = $"  {second.RoomNumber}  ",
            housekeepingStatus = UpdatedStatus
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("room_number_already_exists", body.GetProperty("code").GetString());
        Assert.Equal($"Room number {second.RoomNumber} already exists at this property.",
            body.GetProperty("detail").GetString());

        await AssertSavedRoomAsync(first, first.RoomNumber, first.HousekeepingStatus);
        await AssertSavedRoomAsync(second, second.RoomNumber, second.HousekeepingStatus);
    }

    [Fact]
    public async Task SameRoomNumberAtDifferentProperties_Successful()
    {
        var room = await SeedRoomAsync();
        var other = await SeedRoomAsync(UpdatedNumber);
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/rooms/{room.Id}", new
        {
            roomNumber = other.RoomNumber
        });

        await AssertUpdatedRoomAsync(response, room, other.RoomNumber, room.HousekeepingStatus);
        await AssertSavedRoomAsync(other, other.RoomNumber, other.HousekeepingStatus);
    }

    [Fact]
    public async Task ConcurrentUpdatesToSameNumber_OnlyOneSucceeds()
    {
        var (first, second) = await SeedRoomsAsync();
        using var client = fixture.CreateClient(ClientOptions);
        var responses = await Task.WhenAll(
            client.PatchAsJsonAsync($"/rooms/{first.Id}", new { roomNumber = UpdatedNumber }),
            client.PatchAsJsonAsync($"/rooms/{second.Id}", new { roomNumber = UpdatedNumber }));
        using var firstResponse = responses[0];
        using var secondResponse = responses[1];

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Conflict);
        await AssertSavedRoomAsync(first,
            firstResponse.StatusCode == HttpStatusCode.OK ? UpdatedNumber : first.RoomNumber,
            first.HousekeepingStatus);
        await AssertSavedRoomAsync(second,
            secondResponse.StatusCode == HttpStatusCode.OK ? UpdatedNumber : second.RoomNumber,
            second.HousekeepingStatus);
    }

    [Fact]
    public async Task ConcurrentUpdates_PreserveBothChanges()
    {
        var room = await SeedRoomAsync();
        var url = $"/rooms/{room.Id}";
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var cancellationToken = timeout.Token;
        var commitGate = new CommitGate();
        using var firstHost = fixture.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.ConfigureDbContext<HotelPmsDbContext>(options => options.AddInterceptors(commitGate))));
        using var firstClient = firstHost.CreateClient(ClientOptions);
        using var secondClient = fixture.CreateClient(ClientOptions);

        var firstUpdate = firstClient.PatchAsJsonAsync(url, new { roomNumber = UpdatedNumber }, cancellationToken);
        var secondUpdate = UpdateStatusAsync();
        await Task.WhenAll(firstUpdate, secondUpdate, ReleaseWhenSecondUpdateIsBlockedAsync());
        using var firstResponse = await firstUpdate;
        using var secondResponse = await secondUpdate;

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        await AssertUpdatedRoomAsync(secondResponse, room, UpdatedNumber, UpdatedStatus);

        async Task<HttpResponseMessage> UpdateStatusAsync()
        {
            await commitGate.BackendPid.Task.WaitAsync(cancellationToken);
            return await secondClient.PatchAsJsonAsync(url,
                new { housekeepingStatus = UpdatedStatus }, cancellationToken);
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
    public async Task UnknownRoom_ReturnsNotFound()
    {
        var id = Guid.CreateVersion7();
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/rooms/{id}", new { roomNumber = UpdatedNumber });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal($"Room {id} was not found.", body.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task EmptyRoomId_ReturnsBadRequest()
    {
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/rooms/{Guid.Empty}", new { });
        await AssertValidationErrorAsync(response, "roomId");
    }

    [Fact]
    public async Task NonGuidRoomId_ReturnsBadRequest()
    {
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync("/rooms/not-a-guid", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<Room> SeedRoomAsync(string roomNumber = "101")
    {
        var property = new Property("Test Hotel", new DateOnly(2026, 12, 19), "America/Chicago");
        var roomType = new RoomType(property, "King", "One king bed", 2);
        var room = new Room(roomNumber, HousekeepingStatus.Clean, roomType, property);
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        db.Rooms.Add(room);
        await db.SaveChangesAsync();
        return room;
    }

    private async Task<(Room, Room)> SeedRoomsAsync()
    {
        var property = new Property("Test Hotel", new DateOnly(2026, 12, 19), "America/Chicago");
        var firstRoomType = new RoomType(property, "King", "One king bed", 2);
        var secondRoomType = new RoomType(property, "Queen", "One queen bed", 2);
        var first = new Room("101", HousekeepingStatus.Clean, firstRoomType, property);
        var second = new Room("102", HousekeepingStatus.Clean, secondRoomType, property);
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        db.Rooms.AddRange(first, second);
        await db.SaveChangesAsync();
        return (first, second);
    }

    private async Task AssertUpdatedRoomAsync(
        HttpResponseMessage response, Room original, string roomNumber, HousekeepingStatus housekeepingStatus)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(original.Id, body.GetProperty("id").GetGuid());
        Assert.Equal(original.PropertyId, body.GetProperty("propertyId").GetGuid());
        Assert.Equal(original.RoomTypeId, body.GetProperty("roomTypeId").GetGuid());
        Assert.Equal(roomNumber, body.GetProperty("roomNumber").GetString());
        Assert.Equal(housekeepingStatus.ToString(), body.GetProperty("housekeepingStatus").GetString());

        await AssertSavedRoomAsync(original, roomNumber, housekeepingStatus);
    }

    private async Task AssertSavedRoomAsync(Room original, string roomNumber, HousekeepingStatus housekeepingStatus)
    {
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        var saved = await db.Rooms.SingleAsync(room => room.Id == original.Id);
        Assert.Equal(original.PropertyId, saved.PropertyId);
        Assert.Equal(original.RoomTypeId, saved.RoomTypeId);
        Assert.Equal(roomNumber, saved.RoomNumber);
        Assert.Equal(housekeepingStatus, saved.HousekeepingStatus);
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
