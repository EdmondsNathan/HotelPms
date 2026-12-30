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
        Assert.Equal(reservation.ConfirmationCode, saved.ConfirmationCode);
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

    [Theory]
    [InlineData(ReservationStatus.Upcoming)]
    [InlineData(ReservationStatus.InHouse)]
    public async Task ChangeRoomTypeAndAssignMatchingRoom(ReservationStatus status)
    {
        var reservation = await SeedReservationAsync(status);
        var roomType = await SeedRoomTypeAsync(reservation.RoomType.Property);
        var room = await FindRoomAsync(roomType.Id);

        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/reservations/{reservation.Id}",
            new { roomTypeId = roomType.Id, roomId = room.Id });

        var saved = await AssertUpdatedStayAsync(response, reservation.Id, DateIn, DateOut, roomType.Id);
        Assert.Equal(room.Id, saved.RoomId);
        Assert.Equal(status, saved.ReservationStatus);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InHouseTypeChangeWithoutMatchingRoom_LeavesStayUnchanged(bool supplyMismatchedRoom)
    {
        var reservation = await SeedReservationAsync(ReservationStatus.InHouse);
        var roomType = await SeedRoomTypeAsync(reservation.RoomType.Property);
        using var client = fixture.CreateClient(ClientOptions);

        using var response = await client.PatchAsJsonAsync($"/reservations/{reservation.Id}",
            new { roomTypeId = roomType.Id, roomId = supplyMismatchedRoom ? reservation.RoomId : null });

        await AssertValidationErrorAsync(response, "roomId");
        await AssertUnchangedAsync(reservation);
    }

    [Fact]
    public async Task ConcurrentRoomMoves_OnlyOneCanClaimRoom()
    {
        var reservation = await SeedReservationAsync(ReservationStatus.InHouse);
        var roomType = reservation.RoomType;
        var destination = new Room("102", HousekeepingStatus.Clean, roomType, roomType.Property);
        var secondRoom = new Room("103", HousekeepingStatus.Clean, roomType, roomType.Property);
        var second = new Reservation(CreateGuest(), roomType, DateIn, DateOut, CreateRates(),
            ReservationStatus.InHouse, secondRoom);

        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
            db.Attach(roomType);
            db.Rooms.Add(destination);
            db.Reservations.Add(second);
            await db.SaveChangesAsync();
        }

        using var firstClient = fixture.CreateClient(ClientOptions);
        using var secondClient = fixture.CreateClient(ClientOptions);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var changes = new { roomId = destination.Id };
        var responses = await Task.WhenAll(
            firstClient.PatchAsJsonAsync($"/reservations/{reservation.Id}", changes, timeout.Token),
            secondClient.PatchAsJsonAsync($"/reservations/{second.Id}", changes, timeout.Token));

        using var firstResponse = responses[0];
        using var secondResponse = responses[1];
        var originals = new[] { reservation, second };
        var winner = Assert.Single(Enumerable.Range(0, 2), index => responses[index].StatusCode == HttpStatusCode.OK);
        var loser = 1 - winner;
        await AssertErrorMessageAsync(responses[loser], HttpStatusCode.Conflict,
            "The room is unavailable for the requested dates.");
        await AssertUnchangedAsync(originals[loser]);
        var saved = await LoadReservationAsync(originals[winner].Id);
        Assert.Equal(destination.Id, saved.RoomId);
        Assert.Equal(CreateRates().Select(rate => rate.Money.Amount),
            saved.Rates.OrderBy(rate => rate.Date).Select(rate => rate.Money.Amount));
    }

    [Theory]
    [InlineData(ReservationStatus.CheckedOut)]
    [InlineData(ReservationStatus.Cancelled)]
    [InlineData(ReservationStatus.NoShow)]
    public async Task HistoricalDateCorrection_IgnoresActiveInventory(ReservationStatus status)
    {
        var reservation = await SeedReservationAsync(status);
        var booking = new Reservation(CreateGuest(), reservation.RoomType, DateIn, DateOut, CreateRates(),
            room: reservation.Room);
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
            db.Attach(reservation.Room!);
            db.Reservations.Add(booking);
            await db.SaveChangesAsync();
        }

        using var client = fixture.CreateClient(ClientOptions);
        var shortenedDeparture = DateOut.AddDays(-1);
        using var response = await client.PatchAsJsonAsync($"/reservations/{reservation.Id}",
            new { dateOut = shortenedDeparture });

        var saved = await AssertUpdatedStayAsync(response, reservation.Id, DateIn, shortenedDeparture, reservation.RoomTypeId);
        Assert.Equal(status, saved.ReservationStatus);
    }

    [Fact]
    public async Task InHouseEarlyDeparture_CannotBeBeforeBusinessDate()
    {
        var businessDate = DateIn.AddDays(1);
        var reservation = await SeedReservationAsync(ReservationStatus.InHouse, businessDate);
        using var client = fixture.CreateClient(ClientOptions);
        using var prior = await client.PatchAsJsonAsync($"/reservations/{reservation.Id}", new { dateOut = DateIn });
        await AssertValidationErrorAsync(prior, "dateOut");
        await AssertUnchangedAsync(reservation);

        using var today = await client.PatchAsJsonAsync($"/reservations/{reservation.Id}", new { dateOut = businessDate });
        await AssertUpdatedStayAsync(today, reservation.Id, DateIn, businessDate, reservation.RoomTypeId);
    }

    [Fact]
    public async Task InHouseTypeChange_IgnoresDestinationOccupancyBeforeBusinessDate()
    {
        var businessDate = DateIn.AddDays(1);
        var reservation = await SeedReservationAsync(ReservationStatus.InHouse, businessDate);
        var roomType = await SeedRoomTypeAsync(reservation.RoomType.Property);
        var room = await FindRoomAsync(roomType.Id);
        var priorStay = new Reservation(CreateGuest(), roomType, DateIn, businessDate, [CreateRates()[0]],
            ReservationStatus.InHouse, room);
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
            db.Attach(roomType);
            db.Attach(room);
            db.Reservations.Add(priorStay);
            await db.SaveChangesAsync();
        }

        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/reservations/{reservation.Id}",
            new { roomTypeId = roomType.Id, roomId = room.Id });

        var saved = await AssertUpdatedStayAsync(response, reservation.Id, DateIn, DateOut, roomType.Id);
        Assert.Equal(room.Id, saved.RoomId);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DayUseChecksAvailabilityButStayEndingTodayDoesNot(bool dayUse)
    {
        var businessDate = DateIn.AddDays(1);
        var reservation = await SeedReservationAsync(ReservationStatus.InHouse, businessDate);
        var roomType = await SeedRoomTypeAsync(reservation.RoomType.Property);
        var room = await FindRoomAsync(roomType.Id);
        var booking = new Reservation(CreateGuest(), roomType, DateIn, DateOut, CreateRates(), room: room);
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
            db.Attach(roomType);
            db.Attach(room);
            db.Reservations.Add(booking);
            await db.SaveChangesAsync();
        }

        using var client = fixture.CreateClient(ClientOptions);
        var dateIn = dayUse ? businessDate : DateIn;
        using var response = await client.PatchAsJsonAsync($"/reservations/{reservation.Id}",
            new { dateIn, dateOut = businessDate, roomTypeId = roomType.Id, roomId = room.Id });

        if (dayUse)
        {
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            await AssertUnchangedAsync(reservation);
        }
        else
        {
            var saved = await AssertUpdatedStayAsync(response, reservation.Id, dateIn, businessDate, roomType.Id);
            Assert.Equal(room.Id, saved.RoomId);
        }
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

        await AssertValidationErrorAsync(response, "dateOut");
        await AssertUnchangedAsync(reservation);
    }

    [Fact]
    public async Task UnknownRoomType_ReturnsNotFound()
    {
        var reservation = await SeedReservationAsync();
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/reservations/{reservation.Id}",
            new { roomTypeId = Guid.CreateVersion7() });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("room_type_not_found", body.GetProperty("code").GetString());
        await AssertUnchangedAsync(reservation);
    }

    [Fact]
    public async Task EmptyRoomTypeId_ReturnsValidationError()
    {
        var reservation = await SeedReservationAsync();
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/reservations/{reservation.Id}",
            new { roomTypeId = Guid.Empty });

        await AssertValidationErrorAsync(response, "roomTypeId");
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

        await AssertValidationErrorAsync(response, "roomTypeId",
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

        await AssertValidationErrorAsync(response, "reservationId");
    }

    [Fact]
    public async Task UpcomingUnassignment_ReleasesRoomButNotTypeCapacity()
    {
        var reservation = await SeedReservationAsync();
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/reservations/{reservation.Id}",
            new { roomId = (Guid?)null });

        var saved = await AssertUpdatedStayAsync(response, reservation.Id, DateIn, DateOut, reservation.RoomTypeId);
        Assert.Null(saved.RoomId);
        Assert.Equal(CreateRates().Select(rate => rate.Money.Amount),
            saved.Rates.OrderBy(rate => rate.Date).Select(rate => rate.Money.Amount));

        using var competing = await client.PostAsJsonAsync("/reservations", new
        {
            guestId = reservation.GuestId, roomTypeId = reservation.RoomTypeId, dateIn = DateIn, dateOut = DateOut
        });
        Assert.Equal(HttpStatusCode.Conflict, competing.StatusCode);
        var problem = await competing.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("room_type_unavailable", problem.GetProperty("code").GetString());
    }

    [Theory]
    [InlineData(ReservationStatus.InHouse)]
    [InlineData(ReservationStatus.CheckedOut)]
    [InlineData(ReservationStatus.Cancelled)]
    [InlineData(ReservationStatus.NoShow)]
    public async Task UnassignmentForStatusOtherThanUpcoming_IsRejected(ReservationStatus status)
    {
        var reservation = await SeedReservationAsync(status);
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/reservations/{reservation.Id}",
            new { roomId = (Guid?)null });

        await AssertValidationErrorAsync(response, "roomId");
        await AssertUnchangedAsync(reservation);
    }

    [Fact]
    public async Task RoomOnlyMoveToRoomWithDayUseLaterInStay_ReturnsConflict()
    {
        var reservation = await SeedReservationAsync();
        var dayUse = DateIn.AddDays(1);
        var roomType = reservation.RoomType;
        var destination = new Room("102", HousekeepingStatus.Clean, roomType, roomType.Property);
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
            db.Attach(roomType);
            db.Reservations.Add(new Reservation(CreateGuest(), roomType, dayUse, dayUse,
                [CreateRates().Single(rate => rate.Date == dayUse)], room: destination));
            await db.SaveChangesAsync();
        }

        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/reservations/{reservation.Id}",
            new { roomId = destination.Id });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("room_unavailable", problem.GetProperty("code").GetString());
        await AssertUnchangedAsync(reservation);
    }

    [Fact]
    public async Task OvernightToDayUse_SavesActualCheckoutAndKeepsRetainedRate()
    {
        var reservation = await SeedReservationAsync();
        using var client = fixture.CreateClient(ClientOptions);
        using var response = await client.PatchAsJsonAsync($"/reservations/{reservation.Id}", new { dateOut = DateIn });

        var saved = await AssertUpdatedStayAsync(response, reservation.Id, DateIn, DateIn, reservation.RoomTypeId);
        Assert.Equal(reservation.RoomId, saved.RoomId);
        Assert.Equal(80m, Assert.Single(saved.Rates).Money.Amount);
    }

    [Fact]
    public async Task OverdueUpcoming_RequiresCorrectingArrivalBeforeRoomOnlyEdit()
    {
        var businessDate = DateIn.AddDays(1);
        var reservation = await SeedReservationAsync(businessDate: businessDate);
        using var client = fixture.CreateClient(ClientOptions);
        using var invalid = await client.PatchAsJsonAsync($"/reservations/{reservation.Id}",
            new { roomId = (Guid?)null });

        await AssertValidationErrorAsync(invalid, "dateIn");
        await AssertUnchangedAsync(reservation);

        using var corrected = await client.PatchAsJsonAsync($"/reservations/{reservation.Id}",
            new { dateIn = businessDate });
        await AssertUpdatedStayAsync(corrected, reservation.Id, businessDate, DateOut, reservation.RoomTypeId);
    }

    [Fact]
    public async Task LegacyCheckedOutWithoutRoom_RemainsReadableAndCanBeCorrected()
    {
        var reservation = await SeedReservationAsync(ReservationStatus.CheckedOut, assigned: false);
        var room = await FindRoomAsync(reservation.RoomTypeId);
        using var client = fixture.CreateClient(ClientOptions);
        using var read = await client.GetAsync($"/reservations/{reservation.Id}");
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);

        using var missingRoom = await client.PatchAsJsonAsync($"/reservations/{reservation.Id}", new { });
        await AssertValidationErrorAsync(missingRoom, "roomId");

        using var corrected = await client.PatchAsJsonAsync($"/reservations/{reservation.Id}", new { roomId = room.Id });
        var saved = await AssertUpdatedStayAsync(corrected, reservation.Id, DateIn, DateOut, reservation.RoomTypeId);
        Assert.Equal(room.Id, saved.RoomId);
    }

    private async Task<Reservation> SeedReservationAsync(
        ReservationStatus status = ReservationStatus.Upcoming, DateOnly? businessDate = null, bool assigned = true)
    {
        var property = new Property("Test Hotel", businessDate ?? DateIn, "America/Chicago");
        var roomType = new RoomType(property, "King", "One king bed", 2);
        var room = new Room("101", HousekeepingStatus.Clean, roomType, property);
        var reservation = new Reservation(CreateGuest(), roomType, DateIn, DateOut, CreateRates(), status, assigned ? room : null);
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        if (!assigned)
        {
            db.Rooms.Add(room);
        }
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

    private async Task<Room> FindRoomAsync(Guid roomTypeId)
    {
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        return await db.Rooms.SingleAsync(room => room.RoomTypeId == roomTypeId);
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
        var expectedRateDates = Enumerable.Range(0, Math.Max(1, dateOut.DayNumber - dateIn.DayNumber))
            .Select(dateIn.AddDays).ToArray();
        Assert.Equal(expectedRateDates, body.GetProperty("rates").EnumerateArray()
            .Select(rate => rate.GetProperty("date").Deserialize<DateOnly>()).Order());

        var saved = await LoadReservationAsync(id);
        Assert.Equal(saved.ConfirmationCode, body.GetProperty("confirmationCode").GetString());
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
        Assert.Equal(message, body.GetProperty("detail").GetString());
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
