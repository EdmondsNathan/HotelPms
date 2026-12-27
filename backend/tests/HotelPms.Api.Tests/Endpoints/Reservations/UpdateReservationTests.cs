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

namespace HotelPms.Api.Tests.Endpoints.Reservations;

[Collection("PostgreSQL integration tests")]
public class UpdateReservationTests(PostgresTestFixture fixture)
{
    private static readonly DateOnly DateIn = new(2026, 12, 3);
    private static readonly DateOnly DateOut = DateIn.AddDays(2);
    private static readonly WebApplicationFactoryClientOptions ClientOptions = new()
    {
        BaseAddress = new Uri("https://localhost")
    };

    [Fact]
    public async Task UpdateReservation_Successful()
    {
        var reservation = await SeedReservationAsync();
        var roomType = await SeedRoomTypeAsync(reservation.RoomType.Property);
        var dateIn = DateIn.AddDays(1);
        var dateOut = DateOut.AddDays(1);

        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/reservations/{reservation.Id}",
            new { dateIn, dateOut, roomTypeId = roomType.Id });

        var saved = await AssertUpdatedStayAsync(response, reservation.Id, dateIn, dateOut, roomType.Id);
        Assert.Null(saved.RoomId);
    }

    [Fact]
    public async Task EmptyChanges_Successful()
    {
        var reservation = await SeedReservationAsync();
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/reservations/{reservation.Id}", new { });

        await AssertUpdatedStayAsync(response, reservation.Id, DateIn, DateOut, reservation.RoomTypeId);
        await AssertUnchangedAsync(reservation);
    }

    [Theory]
    [InlineData("dateIn")]
    [InlineData("dateOut")]
    [InlineData("roomTypeId")]
    public async Task MissingFields_Successful(string jsonField)
    {
        var reservation = await SeedReservationAsync();
        var roomType = await SeedRoomTypeAsync(reservation.RoomType.Property);
        var dateIn = DateIn.AddDays(1);
        var dateOut = DateOut.AddDays(1);
        var request = new Dictionary<string, object>
        {
            ["dateIn"] = dateIn,
            ["dateOut"] = dateOut,
            ["roomTypeId"] = roomType.Id
        };
        request.Remove(jsonField);

        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/reservations/{reservation.Id}", request);

        var saved = await AssertUpdatedStayAsync(response, reservation.Id,
            jsonField == "dateIn" ? DateIn : dateIn,
            jsonField == "dateOut" ? DateOut : dateOut,
            jsonField == "roomTypeId" ? reservation.RoomTypeId : roomType.Id);
        if (jsonField == "roomTypeId")
        {
            Assert.Equal(reservation.RoomId, saved.RoomId);
            Assert.Equal(90m, saved.Rates.Single(rate => rate.Date == dateIn).Money.Amount);
        }
    }

    [Fact]
    public async Task ConcurrentUpdates_OneRatePerNight()
    {
        var reservation = await SeedReservationAsync();
        var newDateIn = DateIn.AddDays(1);
        var newDateOut = DateOut.AddDays(1);
        var url = $"/reservations/{reservation.Id}";
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var cancellationToken = timeout.Token;
        var commitGate = new CommitGate();
        using var firstHost = fixture.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.ConfigureDbContext<HotelPmsDbContext>(options => options.AddInterceptors(commitGate))));
        using var firstClient = firstHost.CreateClient(ClientOptions);
        using var secondClient = fixture.CreateClient(ClientOptions);

        var firstUpdate = firstClient.PatchAsJsonAsync(url, new { dateOut = newDateOut }, cancellationToken);
        var secondUpdate = MoveCheckInAsync();
        await Task.WhenAll(firstUpdate, secondUpdate, ReleaseWhenSecondUpdateIsBlockedAsync());
        using var firstResponse = await firstUpdate;
        using var secondResponse = await secondUpdate;
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        var saved = await AssertUpdatedStayAsync(
            secondResponse, reservation.Id, newDateIn, newDateOut, reservation.RoomTypeId);
        Assert.Equal(90m, saved.Rates.Single(rate => rate.Date == newDateIn).Money.Amount);

        async Task<HttpResponseMessage> MoveCheckInAsync()
        {
            await commitGate.BackendPid.Task.WaitAsync(cancellationToken);
            return await secondClient.PatchAsJsonAsync(url, new { dateIn = newDateIn }, cancellationToken);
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
    public async Task UnknownReservationId_NotFound()
    {
        var id = Guid.CreateVersion7();
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/reservations/{id}", new { });

        await AssertErrorMessageAsync(response, HttpStatusCode.NotFound, $"Reservation {id} was not found.");
    }

    [Fact]
    public async Task ReservationNotUpcoming_Conflict()
    {
        var reservation = await SeedReservationAsync(ReservationStatus.InHouse);
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/reservations/{reservation.Id}",
            new { dateOut = DateOut.AddDays(1) });

        await AssertErrorMessageAsync(response, HttpStatusCode.Conflict,
            "Reservation status must be upcoming to update.");
        await AssertUnchangedAsync(reservation);
    }

    [Theory]
    [InlineData("""{"dateIn":"2026-12-06","dateOut":"2026-12-05"}""")]
    [InlineData("""{"dateIn":"2026-12-06"}""")]
    [InlineData("""{"dateOut":"2026-12-02"}""")]
    public async Task InvalidDateRange_ValidationError(string json)
    {
        var reservation = await SeedReservationAsync();
        using var client = fixture.CreateClient(ClientOptions);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await client.PatchAsync($"/reservations/{reservation.Id}", content);

        await AssertValidationErrorAsync(response, "DateOut");
        await AssertUnchangedAsync(reservation);
    }

    [Theory]
    [InlineData(false, "Room type not found.")]
    [InlineData(true, "Room Type Id must not be empty GUID.")]
    public async Task InvalidRoomType_ValidationError(bool emptyId, string message)
    {
        var reservation = await SeedReservationAsync();
        var roomTypeId = emptyId ? Guid.Empty : Guid.CreateVersion7();
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/reservations/{reservation.Id}", new { roomTypeId });

        await AssertValidationErrorAsync(response, "RoomTypeId", message);
        await AssertUnchangedAsync(reservation);
    }

    [Fact]
    public async Task RoomTypeDifferentProperty_ValidationError()
    {
        var reservation = await SeedReservationAsync();
        var roomType = await SeedRoomTypeAsync(new Property("Other Hotel", new DateOnly(2026, 12, 19), "America/Chicago"));
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/reservations/{reservation.Id}",
            new { roomTypeId = roomType.Id });

        await AssertValidationErrorAsync(response, "RoomTypeId",
            "The room type must belong to the reservation's current property.");
        await AssertUnchangedAsync(reservation);
    }

    [Fact]
    public async Task RoomTypeUnavailable_Conflict()
    {
        var reservation = await SeedReservationAsync();
        var roomType = await SeedRoomTypeAsync(reservation.RoomType.Property);
        var guest = CreateGuest();
        var booking = new Reservation(guest, roomType, DateIn, DateOut, CreateRates());
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
            db.Attach(roomType);
            db.Reservations.Add(booking);
            await db.SaveChangesAsync();
        }

        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/reservations/{reservation.Id}",
            new { roomTypeId = roomType.Id });

        await AssertErrorMessageAsync(response, HttpStatusCode.Conflict,
            "The room type is unavailable for the requested dates");
        await AssertUnchangedAsync(reservation);
    }

    [Fact]
    public async Task InvalidRoute_NotFound()
    {
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/reservations/{Guid.CreateVersion7()}/extra", new { });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task NonGuidReservationId_BadRequest()
    {
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync("/reservations/not-a-guid", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task EmptyReservationId_ValidationError()
    {
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/reservations/{Guid.Empty}", new { });

        await AssertValidationErrorAsync(response, "ReservationId");
    }

    private async Task<Reservation> SeedReservationAsync(ReservationStatus status = ReservationStatus.Upcoming)
    {
        var property = new Property("Test Hotel", new DateOnly(2026, 12, 19), "America/Chicago");
        var roomType = new RoomType(property, "King", "One king bed", 2);
        var room = new Room("101", HousekeepingStatus.Clean, roomType, property);
        var reservation = new Reservation(CreateGuest(), roomType, DateIn, DateOut, CreateRates(), status, room);
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        db.Reservations.Add(reservation);
        await db.SaveChangesAsync();
        return reservation;
    }

    private async Task<RoomType> SeedRoomTypeAsync(Property property)
    {
        var roomType = new RoomType(property, "Queen", "One queen bed", 2);
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        if (await db.Properties.AnyAsync(existing => existing.Id == property.Id))
        {
            db.Attach(property);
        }

        db.Rooms.Add(new Room("102", HousekeepingStatus.Clean, roomType, property));
        await db.SaveChangesAsync();
        return roomType;
    }

    private static Guest CreateGuest() => new(
        new Name("Jane", "Doe"),
        new ContactInfo(null, null, new EmailAddress("jane.doe@example.com")));

    private static List<Rate> CreateRates() =>
    [
        new Rate { Date = DateIn, Money = new Money { Amount = 80m, Currency = "USD" } },
        new Rate { Date = DateIn.AddDays(1), Money = new Money { Amount = 90m, Currency = "USD" } }
    ];

    private async Task<Reservation> LoadReservationAsync(Guid id)
    {
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        return await db.Reservations.AsNoTracking().SingleAsync(reservation => reservation.Id == id);
    }

    private async Task<Reservation> AssertUpdatedStayAsync(
        HttpResponseMessage response, Guid id, DateOnly dateIn, DateOnly dateOut, Guid roomTypeId)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(id, body.GetProperty("id").GetGuid());
        Assert.Equal(dateIn, body.GetProperty("dateIn").Deserialize<DateOnly>());
        Assert.Equal(dateOut, body.GetProperty("dateOut").Deserialize<DateOnly>());
        Assert.Equal(roomTypeId, body.GetProperty("roomTypeId").GetGuid());
        var expectedRateDates = Enumerable.Range(0, dateOut.DayNumber - dateIn.DayNumber)
            .Select(dateIn.AddDays).ToArray();
        Assert.Equal(expectedRateDates, body.GetProperty("rates").EnumerateArray()
            .Select(rate => rate.GetProperty("date").Deserialize<DateOnly>()).Order());

        var saved = await LoadReservationAsync(id);
        Assert.Equal(dateIn, saved.DateIn);
        Assert.Equal(dateOut, saved.DateOut);
        Assert.Equal(roomTypeId, saved.RoomTypeId);
        Assert.Equal(expectedRateDates, saved.Rates.Select(rate => rate.Date).Order());
        return saved;
    }

    private async Task AssertUnchangedAsync(Reservation original)
    {
        var saved = await LoadReservationAsync(original.Id);
        Assert.Equal(original.DateIn, saved.DateIn);
        Assert.Equal(original.DateOut, saved.DateOut);
        Assert.Equal(original.RoomTypeId, saved.RoomTypeId);
        Assert.Equal(original.RoomId, saved.RoomId);
        Assert.Equal(original.ReservationStatus, saved.ReservationStatus);
        Assert.Equal(
            original.Rates.OrderBy(rate => rate.Date).Select(rate => (rate.Date, rate.Money)),
            saved.Rates.OrderBy(rate => rate.Date).Select(rate => (rate.Date, rate.Money)));
    }

    private static async Task AssertValidationErrorAsync(
        HttpResponseMessage response, string property, string? message = null)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var errors = body.GetProperty("errors").GetProperty(property).EnumerateArray();
        if (message is null)
        {
            Assert.NotEmpty(errors);
        }
        else
        {
            Assert.Contains(errors, error => error.GetString() == message);
        }
    }

    private static async Task AssertErrorMessageAsync(
        HttpResponseMessage response, HttpStatusCode statusCode, string message)
    {
        Assert.Equal(statusCode, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(message, body.GetProperty("message").GetString());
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
