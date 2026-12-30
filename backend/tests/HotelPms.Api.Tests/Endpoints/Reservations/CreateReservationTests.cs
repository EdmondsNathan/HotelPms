using System.Net;
using System.Text.Json;
using HotelPms.Domain.Entities;
using HotelPms.Domain.Enums;
using HotelPms.Domain.ValueObjects;
using HotelPms.Persistence.Context;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HotelPms.Api.Tests.Endpoints.Reservations;

[Collection("PostgreSQL integration tests")]
public class CreateReservationTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task PostReservations_Successful()
    {
        var (guestId, roomTypeId) = await SeedReservationReferencesAsync();

        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync("/reservations", new
        {
            guestId,
            roomTypeId,
            dateIn = "2026-12-03",
            dateOut = "2026-12-04"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = body.GetProperty("id").GetGuid();
        var code = body.GetProperty("confirmationCode").GetString();
        Assert.NotEqual(Guid.Empty, id);
        Assert.Matches("^R[0-9]{8}$", code!);

        using var details = await client.GetAsync(response.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, details.StatusCode);
        var detailsBody = await details.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(code, detailsBody.GetProperty("confirmationCode").GetString());
    }

    [Fact]
    public async Task ConfirmationCodeCollision_RetriesInsert()
    {
        var (guestId, roomTypeId) = await SeedReservationReferencesAsync();

        using var client = CreateClient();
        using var first = await client.PostAsJsonAsync("/reservations",
            new { guestId, roomTypeId, dateIn = "2026-12-03", dateOut = "2026-12-04" });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        var firstBody = await first.Content.ReadFromJsonAsync<JsonElement>();
        var existingCode = firstBody.GetProperty("confirmationCode").GetString();

        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        await db.Database.ExecuteSqlRawAsync(
            """
            CREATE SEQUENCE "ConfirmationCollisionAttempts";
            CREATE FUNCTION force_confirmation_collision() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN
                IF nextval('"ConfirmationCollisionAttempts"') = 1 THEN
                    SELECT "ConfirmationCode" INTO NEW."ConfirmationCode"
                    FROM "Reservations" WHERE "GuestId" = NEW."GuestId";
                END IF;
                RETURN NEW;
            END;
            $$;
            CREATE TRIGGER force_confirmation_collision BEFORE INSERT ON "Reservations"
            FOR EACH ROW EXECUTE FUNCTION force_confirmation_collision();
            """);

        try
        {
            using var second = await client.PostAsJsonAsync("/reservations",
                new { guestId, roomTypeId, dateIn = "2026-12-04", dateOut = "2026-12-05" });

            Assert.Equal(HttpStatusCode.Created, second.StatusCode);
            var body = await second.Content.ReadFromJsonAsync<JsonElement>();
            Assert.NotEqual(existingCode, body.GetProperty("confirmationCode").GetString());
            var attempts = await db.Database.SqlQueryRaw<long>(
                """SELECT last_value AS "Value" FROM "ConfirmationCollisionAttempts" """).SingleAsync();
            Assert.Equal(2, attempts);
        }
        finally
        {
            await db.Database.ExecuteSqlRawAsync(
                """
                DROP TRIGGER force_confirmation_collision ON "Reservations";
                DROP FUNCTION force_confirmation_collision();
                DROP SEQUENCE "ConfirmationCollisionAttempts";
                """);
        }
    }

    [Fact]
    public async Task ConcurrentRequestsForLastRoom_CreateOneReservation()
    {
        var (firstGuestId, roomTypeId) = await SeedReservationReferencesAsync();
        var secondGuest = new Guest(
            new Name("John", "Doe"),
            new ContactInfo(null, null, new EmailAddress("john.doe@example.com")));

        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
            db.Guests.Add(secondGuest);
            await db.SaveChangesAsync();
        }

        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var firstRequest = BookRoomAsync(firstGuestId);
        var secondRequest = BookRoomAsync(secondGuest.Id);
        start.SetResult();

        var responses = await Task.WhenAll(firstRequest, secondRequest);
        using var firstResponse = responses[0];
        using var secondResponse = responses[1];

        Assert.Equal(
            [HttpStatusCode.Created, HttpStatusCode.Conflict],
            responses.Select(response => response.StatusCode).Order().ToArray());

        var conflict = responses.Single(response => response.StatusCode == HttpStatusCode.Conflict);
        var body = await conflict.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal("room_type_unavailable", body.GetProperty("code").GetString());

        await using var verificationScope = fixture.Services.CreateAsyncScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();

        Assert.Equal(1, await verificationDb.Reservations.CountAsync(reservation =>
            reservation.RoomTypeId == roomTypeId));

        async Task<HttpResponseMessage> BookRoomAsync(Guid guestId)
        {
            await start.Task;

            using var client = CreateClient();
            return await client.PostAsJsonAsync("/reservations", new
            {
                guestId,
                roomTypeId,
                dateIn = "2026-12-03",
                dateOut = "2026-12-04"
            });
        }
    }

    [Theory]
    [InlineData("guestId", "Guest")]
    [InlineData("roomTypeId", "Room Type")]
    public async Task UnknownId_ReturnsNotFound(string jsonField, string entityName)
    {
        var (guestId, roomTypeId) = await SeedReservationReferencesAsync();
        var unknownId = Guid.CreateVersion7();
        var request = new Dictionary<string, object>
        {
            ["guestId"] = guestId,
            ["roomTypeId"] = roomTypeId,
            ["dateIn"] = "2026-12-03",
            ["dateOut"] = "2026-12-04"
        };
        request[jsonField] = unknownId;

        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync("/reservations", request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal($"{entityName} {unknownId} was not found.", body.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task DateOutBeforeDateIn_ReturnsBadRequest()
    {
        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync("/reservations", new
        {
            guestId = Guid.CreateVersion7(),
            roomTypeId = Guid.CreateVersion7(),
            dateIn = "2026-12-03",
            dateOut = "2026-12-02"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.GetProperty("errors").TryGetProperty("dateOut", out _));
    }

    [Theory]
    [InlineData("guestId", "guestId")]
    [InlineData("roomTypeId", "roomTypeId")]
    [InlineData("dateIn", "dateIn")]
    [InlineData("dateOut", "dateOut")]
    public async Task MissingField_ReturnsBadRequest(string jsonField, string errorKey)
    {
        var request = new Dictionary<string, object>
        {
            ["guestId"] = Guid.CreateVersion7(),
            ["roomTypeId"] = Guid.CreateVersion7(),
            ["dateIn"] = "2026-12-03",
            ["dateOut"] = "2026-12-04"
        };
        Assert.True(request.Remove(jsonField));

        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync("/reservations", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(
            body.GetProperty("errors").TryGetProperty(errorKey, out _),
            $"Expected a validation error for {errorKey}.");
    }

    [Theory]
    [InlineData(2, HttpStatusCode.BadRequest)]
    [InlineData(3, HttpStatusCode.Created)]
    [InlineData(4, HttpStatusCode.Created)]
    public async Task DayUse_UsesSelectedPropertyBusinessDateAndOneRate(int arrivalDay, HttpStatusCode expected)
    {
        await SeedReservationReferencesAsync(businessDate: new DateOnly(2026, 12, 1));
        var (guestId, roomTypeId) = await SeedReservationReferencesAsync();
        var arrival = new DateOnly(2026, 12, arrivalDay);
        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync("/reservations", new
        {
            guestId, roomTypeId, dateIn = arrival, dateOut = arrival
        });

        Assert.Equal(expected, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        if (expected == HttpStatusCode.BadRequest)
        {
            Assert.Equal("validation_failed", body.GetProperty("code").GetString());
            Assert.NotEmpty(body.GetProperty("errors").GetProperty("dateIn").EnumerateArray());
            return;
        }

        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        var id = body.GetProperty("id").GetGuid();
        var reservation = await db.Reservations.SingleAsync(x => x.Id == id);
        Assert.Equal(ReservationStatus.Upcoming, reservation.ReservationStatus);
        Assert.Null(reservation.RoomId);
        var rate = Assert.Single(reservation.Rates);
        Assert.Equal(arrival, rate.Date);
        Assert.Equal(50m, rate.Money.Amount);
        Assert.Equal("USD", rate.Money.Currency);
    }

    [Theory]
    [InlineData(false, HttpStatusCode.Created)]
    [InlineData(true, HttpStatusCode.Conflict)]
    public async Task CapacityCountsReservationsPerDateEvenWithoutRateRows(bool sameDate, HttpStatusCode expected)
    {
        var (guestId, roomTypeId) = await SeedReservationReferencesAsync(roomCount: 2);
        var firstDate = new DateOnly(2026, 12, 3);
        var secondDate = sameDate ? firstDate : firstDate.AddDays(1);
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
            var roomType = await db.RoomTypes.SingleAsync(x => x.Id == roomTypeId);
            var guest = await db.Guests.SingleAsync(x => x.Id == guestId);
            var first = BookOneNight(firstDate);
            var second = BookOneNight(secondDate);
            db.Reservations.AddRange(first, second);
            await db.SaveChangesAsync();
            await db.Database.ExecuteSqlAsync($"""
                DELETE FROM "ReservationRates"
                WHERE "ReservationId" IN ({first.Id}, {second.Id})
                """);

            Reservation BookOneNight(DateOnly date) => new(guest, roomType, date, date.AddDays(1),
                [new Rate { Date = date, Money = new Money { Amount = 75m, Currency = "USD" } }]);
        }

        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync("/reservations", new
        {
            guestId, roomTypeId, dateIn = firstDate, dateOut = firstDate.AddDays(2)
        });

        Assert.Equal(expected, response.StatusCode);
        if (expected == HttpStatusCode.Conflict)
        {
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("room_type_unavailable", body.GetProperty("code").GetString());
        }
    }

    [Theory]
    [InlineData(false, 0, HttpStatusCode.Created)]
    [InlineData(true, 0, HttpStatusCode.Conflict)]
    [InlineData(true, 1, HttpStatusCode.Conflict)]
    public async Task BookingCapacity_UsesOccupiedDatesAtAndAfterArrival(
        bool existingStayIsDayUse, int existingCheckoutOffset, HttpStatusCode expected)
    {
        var (guestId, roomTypeId) = await SeedReservationReferencesAsync();
        var requestedArrival = new DateOnly(2026, 12, 4);
        var existingCheckout = requestedArrival.AddDays(existingCheckoutOffset);
        var existingArrival = existingStayIsDayUse ? existingCheckout : existingCheckout.AddDays(-1);
        var requestedCheckout = requestedArrival.AddDays(2);
        using var client = CreateClient();

        using var first = await client.PostAsJsonAsync("/reservations",
            new { guestId, roomTypeId, dateIn = existingArrival, dateOut = existingCheckout });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        using var second = await client.PostAsJsonAsync("/reservations",
            new { guestId, roomTypeId, dateIn = requestedArrival, dateOut = requestedCheckout });
        Assert.Equal(expected, second.StatusCode);
        if (expected == HttpStatusCode.Conflict)
        {
            var body = await second.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("room_type_unavailable", body.GetProperty("code").GetString());
        }
    }

    private async Task<(Guid GuestId, Guid RoomTypeId)> SeedReservationReferencesAsync(
        int roomCount = 1, DateOnly? businessDate = null)
    {
        var guest = new Guest(
            new Name("Jane", "Doe"),
            new ContactInfo(null, null, new EmailAddress("jane.doe@example.com")));
        var property = new Property("Test Hotel", businessDate ?? new DateOnly(2026, 12, 3), "America/Chicago");
        var roomType = new RoomType(property, "King", "One king bed", 2);

        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        db.AddRange(guest, property, roomType);
        db.Rooms.AddRange(Enumerable.Range(101, roomCount)
            .Select(number => new Room(number.ToString(), HousekeepingStatus.Clean, roomType, property)));
        await db.SaveChangesAsync();

        return (guest.Id, roomType.Id);
    }

    private HttpClient CreateClient() =>
        fixture.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
}
