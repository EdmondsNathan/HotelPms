using System.Net;
using System.Text.Json;
using HotelPms.Domain.Entities;
using HotelPms.Domain.Enums;
using HotelPms.Domain.ValueObjects;
using HotelPms.Persistence.Context;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace HotelPms.Api.Tests.Endpoints.Reservations;

[Collection("PostgreSQL integration tests")]
public class GetReservationTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task GetReservation_Successful()
    {
        var guest = new Guest(
            new Name("Jane", "Doe"),
            new ContactInfo(null, null, new EmailAddress("jane.doe@example.com")));
        var property = new Property("Test Hotel", new DateOnly(2026, 12, 19), "America/Chicago");
        var roomType = new RoomType(property, "King", "One king bed", 2);
        var room = new Room("101", HousekeepingStatus.Clean, roomType, property);
        var dateIn = new DateOnly(2026, 12, 3);
        var dateOut = dateIn.AddDays(1);
        var rate = new Rate
        {
            Date = dateIn,
            Money = new Money { Amount = 125.50m, Currency = "USD" }
        };
        var reservation = new Reservation(
            guest, roomType, dateIn, dateOut, [rate], ReservationStatus.InHouse, room);

        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
            db.Reservations.Add(reservation);
            await db.SaveChangesAsync();
        }

        using var client = CreateClient();
        using var response = await client.GetAsync($"/reservations/{reservation.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(reservation.Id, body.GetProperty("id").GetGuid());
        Assert.Equal(dateIn, body.GetProperty("dateIn").Deserialize<DateOnly>());
        Assert.Equal(dateOut, body.GetProperty("dateOut").Deserialize<DateOnly>());
        Assert.Equal(reservation.ReservationStatus.ToString(), body.GetProperty("reservationStatus").GetString());
        Assert.Equal(guest.Id, body.GetProperty("guestId").GetGuid());
        Assert.Equal(room.Id, body.GetProperty("roomId").GetGuid());
        Assert.Equal(roomType.Id, body.GetProperty("roomTypeId").GetGuid());

        Assert.Equal("King", body.GetProperty("roomTypeName").GetString());
        Assert.Equal("101", body.GetProperty("roomNumber").GetString());
        var guestSummary = body.GetProperty("guest");
        Assert.Equal("Jane Doe", guestSummary.GetProperty("name").GetString());
        Assert.Equal("jane.doe@example.com", guestSummary.GetProperty("email").GetString());

        var returnedRate = Assert.Single(body.GetProperty("rates").EnumerateArray());
        Assert.Equal(rate.Date, returnedRate.GetProperty("date").Deserialize<DateOnly>());
        var money = returnedRate.GetProperty("money");
        Assert.Equal(rate.Money.Amount, money.GetProperty("amount").GetDecimal());
        Assert.Equal(rate.Money.Currency, money.GetProperty("currency").GetString());
    }

    [Fact]
    public async Task UnknownId_ReturnsNotFound()
    {
        var id = Guid.CreateVersion7();

        using var client = CreateClient();
        using var response = await client.GetAsync($"/reservations/{id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal($"Reservation {id} was not found.", body.GetProperty("message").GetString());
    }

    [Fact]
    public async Task EmptyId_ReturnsBadRequest()
    {
        using var client = CreateClient();

        using var response = await client.GetAsync($"/reservations/{Guid.Empty}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEmpty(body.GetProperty("errors").GetProperty("Id").EnumerateArray());
    }

    [Fact]
    public async Task NotAGuid_ReturnsBadRequest()
    {
        using var client = CreateClient();
        using var response = await client.GetAsync("/reservations/not-a-guid");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private HttpClient CreateClient() =>
        fixture.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
}
