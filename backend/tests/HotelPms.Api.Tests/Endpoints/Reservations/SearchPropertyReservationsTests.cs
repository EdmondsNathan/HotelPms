using System.Net;
using System.Text.Json;
using HotelPms.Application.Reservations.SearchPropertyReservations;
using HotelPms.Domain.Entities;
using HotelPms.Domain.Enums;
using HotelPms.Domain.ValueObjects;
using HotelPms.Persistence.Context;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace HotelPms.Api.Tests.Endpoints.Reservations;

[Collection("PostgreSQL integration tests")]
public class SearchPropertyReservationsTests(PostgresTestFixture fixture)
{
    private const string DateRange = "startDate=2026-12-10&endDate=2026-12-20&dateFilter=DateIn";

    [Theory]
    [InlineData("")]
    [InlineData("&dateFilter=StayOverlap")]
    public async Task StayOverlapIncludesContinuingStaysAndBothBoundaries(string filter)
    {
        var property = new Property("Test Hotel", new DateOnly(2026, 12, 19), "America/Chicago");
        var roomType = CreateRoomType(property);
        var guest = CreateGuest();
        var continuing = CreateReservation(roomType, guest, 6, 22);
        var departsOnStart = CreateReservation(roomType, guest, 8, 10);
        var arrivesOnEnd = CreateReservation(roomType, guest, 20, 21);
        await SaveAsync(continuing, departsOnStart, arrivesOnEnd,
            CreateReservation(roomType, guest, 7, 9),
            CreateReservation(roomType, guest, 21, 22));

        using var client = CreateClient();
        using var response = await client.GetAsync(RequestPath(property.Id,
            "startDate=2026-12-10&endDate=2026-12-20" + filter));

        await AssertPageAsync(response, 1, 50, false, continuing.Id, departsOnStart.Id, arrivesOnEnd.Id);
    }

    [Fact]
    public async Task ArrivalRangeReturnsOnlyMatchingReservationsAtRequestedProperty()
    {
        var property = new Property("Test Hotel", new DateOnly(2026, 12, 19), "America/Chicago");
        var roomType = CreateRoomType(property);
        var otherRoomType = CreateRoomType(new Property("Other Hotel", new DateOnly(2026, 12, 19), "America/Chicago"));
        var guest = CreateGuest();
        var startsOnEnd = CreateReservation(roomType, guest, 20, 22);
        var withinRange = CreateReservation(roomType, guest, 12, 14);
        var endsOnStart = CreateReservation(roomType, guest, 8, 10);
        await SaveAsync(
            startsOnEnd, withinRange, endsOnStart,
            CreateReservation(roomType, guest, 7, 9),
            CreateReservation(roomType, guest, 21, 22),
            CreateReservation(otherRoomType, guest, 12, 14));

        using var client = CreateClient();
        using var response = await client.GetAsync(RequestPath(property.Id, DateRange));

        var body = await AssertPageAsync(response, 1, 50, false,
            withinRange.Id, startsOnEnd.Id);
        var item = body.GetProperty("items")[0];
        Assert.Equal(guest.Id, item.GetProperty("guestId").GetGuid());
        Assert.Equal(roomType.Id, item.GetProperty("roomTypeId").GetGuid());
        Assert.Equal(withinRange.DateIn, item.GetProperty("dateIn").Deserialize<DateOnly>());
        Assert.Equal(withinRange.DateOut, item.GetProperty("dateOut").Deserialize<DateOnly>());
        var rate = item.GetProperty("rates").EnumerateArray().First();
        Assert.Equal(125m, rate.GetProperty("money").GetProperty("amount").GetDecimal());
    }

    [Fact]
    public async Task ExistingPropertyWithNoMatches_ReturnsEmptyPage()
    {
        var property = new Property("Test Hotel", new DateOnly(2026, 12, 19), "America/Chicago");
        await SaveAsync(CreateReservation(CreateRoomType(property), CreateGuest(), 5, 6));

        using var client = CreateClient();
        using var response = await client.GetAsync(RequestPath(property.Id, DateRange));

        await AssertPageAsync(response, 1, 50, false);
    }

    [Fact]
    public async Task ArrivalRange_IncludesBothBoundariesAndExcludesOtherArrivals()
    {
        var property = new Property("Test Hotel", new DateOnly(2026, 12, 19), "America/Chicago");
        var roomType = CreateRoomType(property);
        var guest = CreateGuest();
        var startsAtStart = CreateReservation(roomType, guest, 10, 11);
        var startsAtEnd = CreateReservation(roomType, guest, 20, 21);
        await SaveAsync(startsAtStart, startsAtEnd,
            CreateReservation(roomType, guest, 9, 11),
            CreateReservation(roomType, guest, 21, 22));

        using var client = CreateClient();
        using var response = await client.GetAsync(RequestPath(property.Id, DateRange));

        await AssertPageAsync(response, 1, 50, false, startsAtStart.Id, startsAtEnd.Id);
    }

    [Fact]
    public async Task DepartureRange_IncludesBothBoundariesAndExcludesOtherDepartures()
    {
        var property = new Property("Test Hotel", new DateOnly(2026, 12, 19), "America/Chicago");
        var roomType = CreateRoomType(property);
        var guest = CreateGuest();
        var leavesAtStart = CreateReservation(roomType, guest, 8, 10);
        var leavesAtEnd = CreateReservation(roomType, guest, 19, 20);
        await SaveAsync(leavesAtStart, leavesAtEnd,
            CreateReservation(roomType, guest, 8, 9),
            CreateReservation(roomType, guest, 18, 21),
            CreateReservation(roomType, guest, 21, 22));

        using var client = CreateClient();
        using var response = await client.GetAsync(RequestPath(property.Id, "startDate=2026-12-10&endDate=2026-12-20&dateFilter=DateOut"));

        await AssertPageAsync(response, 1, 50, false, leavesAtStart.Id, leavesAtEnd.Id);
    }

    [Fact]
    public async Task ExactDepartureDayWithInHouseStatus_ReturnsDueOutExactlyOnce()
    {
        var property = new Property("Test Hotel", new DateOnly(2026, 12, 19), "America/Chicago");
        var roomType = CreateRoomType(property);
        var guest = CreateGuest();
        var dueOut = CreateReservation(roomType, guest, 17, 19, ReservationStatus.InHouse);
        await SaveAsync(dueOut,
            CreateReservation(roomType, guest, 18, 20, ReservationStatus.InHouse),
            CreateReservation(roomType, guest, 17, 19, ReservationStatus.Upcoming));

        using var client = CreateClient();
        using var response = await client.GetAsync(RequestPath(property.Id,
            "startDate=2026-12-19&endDate=2026-12-19&dateFilter=DateOut&statuses=InHouse"));

        await AssertPageAsync(response, 1, 50, false, dueOut.Id);
    }

    [Theory]
    [InlineData("Today", "arrival,departure,continuing,checkedInToday")]
    [InlineData("InHouse", "departure,continuing,checkedInToday")]
    [InlineData("Upcoming", "futureArrival")]
    public async Task NamedViews_ResolveAgainstThePropertyBusinessDate(string view, string expectedStays)
    {
        var property = new Property("Test Hotel", new DateOnly(2026, 12, 19), "America/Chicago");
        var roomType = CreateRoomType(property);
        var guest = CreateGuest();
        var stays = new Dictionary<string, Reservation>
        {
            ["arrival"] = CreateReservation(roomType, guest, 19, 21, ReservationStatus.Upcoming),
            ["departure"] = CreateReservation(roomType, guest, 17, 19, ReservationStatus.InHouse),
            ["continuing"] = CreateReservation(roomType, guest, 18, 21, ReservationStatus.InHouse),
            ["checkedInToday"] = CreateReservation(roomType, guest, 19, 22, ReservationStatus.InHouse),
        };
        stays["futureArrival"] = CreateReservation(roomType, guest, 20, 21, ReservationStatus.Upcoming);
        await SaveAsync([.. stays.Values,
            CreateReservation(roomType, guest, 16, 18, ReservationStatus.CheckedOut)]);

        using var client = CreateClient();
        using var response = await client.GetAsync(RequestPath(property.Id,
            $"view={view}"));

        var expectedIds = expectedStays.Split(',')
            .Select(name => stays[name])
            .OrderBy(stay => stay.DateIn)
            .ThenBy(stay => stay.Id)
            .Select(stay => stay.Id)
            .ToArray();
        await AssertPageAsync(response, 1, 50, false, expectedIds);
    }

    [Fact]
    public async Task DateRangeComposesWithStatusesBeforePagination()
    {
        var property = new Property("Test Hotel", new DateOnly(2026, 12, 19), "America/Chicago");
        var roomType = CreateRoomType(property);
        var guest = CreateGuest();
        var upcoming = CreateReservation(roomType, guest, 10, 13, ReservationStatus.Upcoming);
        var inHouse = CreateReservation(roomType, guest, 13, 14, ReservationStatus.InHouse);
        await SaveAsync(
            CreateReservation(roomType, guest, 11, 12, ReservationStatus.Upcoming),
            upcoming,
            CreateReservation(roomType, guest, 14, 15, ReservationStatus.Cancelled),
            CreateReservation(roomType, guest, 14, 18, ReservationStatus.Upcoming),
            inHouse,
            CreateReservation(roomType, guest, 15, 16, ReservationStatus.InHouse));

        using var client = CreateClient();
        const string query = "startDate=2026-12-13&endDate=2026-12-15&dateFilter=DateOut"
            + "&statuses=Upcoming&statuses=InHouse&pageSize=1";
        using var first = await client.GetAsync(RequestPath(property.Id, query));
        using var second = await client.GetAsync(RequestPath(property.Id, query + "&page=2"));

        await AssertPageAsync(first, 1, 1, true, upcoming.Id);
        await AssertPageAsync(second, 2, 1, false, inHouse.Id);
    }

    [Fact]
    public async Task UnknownProperty_ReturnsNotFound()
    {
        var id = Guid.CreateVersion7();
        using var client = CreateClient();
        using var response = await client.GetAsync(RequestPath(id, DateRange));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal($"Property {id} was not found.", body.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Pagination_BreaksSortTiesByIdAndReportsNextPage()
    {
        var property = new Property("Test Hotel", new DateOnly(2026, 12, 19), "America/Chicago");
        var roomType = CreateRoomType(property);
        var guest = CreateGuest();
        var first = CreateReservation(roomType, guest);
        var second = CreateReservation(roomType, guest);
        var third = CreateReservation(roomType, guest);
        var ids = new[] { first.Id, second.Id, third.Id }.Order().ToArray();
        var reservations = new[] { first, second, third }.OrderByDescending(r => r.Id).ToArray();
        await SaveAsync(reservations);

        using var client = CreateClient();
        using var page1 = await client.GetAsync(RequestPath(property.Id, $"{DateRange}&page=1&pageSize=2"));
        using var page2 = await client.GetAsync(RequestPath(property.Id, $"{DateRange}&page=2&pageSize=2"));
        using var page3 = await client.GetAsync(RequestPath(property.Id, $"{DateRange}&page=3&pageSize=2"));

        await AssertPageAsync(page1, 1, 2, true, ids[0], ids[1]);
        await AssertPageAsync(page2, 2, 2, false, ids[2]);
        await AssertPageAsync(page3, 3, 2, false);
    }

    [Fact]
    public async Task GuestName_MatchesFirstOrLastName()
    {
        var property = new Property("Test Hotel", new DateOnly(2026, 12, 19), "America/Chicago");
        var roomType = CreateRoomType(property);
        var firstNameMatch = CreateReservation(roomType, CreateGuest("Joanna", "Smith"), 12, 13);
        var lastNameMatch = CreateReservation(roomType, CreateGuest("John", "Hanna"), 13, 14);
        await SaveAsync(firstNameMatch, lastNameMatch,
            CreateReservation(roomType, CreateGuest("John", "Smith")));

        using var client = CreateClient();
        using var response = await client.GetAsync(RequestPath(property.Id, $"{DateRange}&guestName=anna"));

        await AssertPageAsync(response, 1, 50, false, firstNameMatch.Id, lastNameMatch.Id);
    }

    [Theory]
    [InlineData(" john ", true)]
    [InlineData("JOHN SMITH", false)]
    [InlineData("%_!", false)]
    [InlineData("  ", true)]
    public async Task SearchText_MatchesGuestNamesWithoutTreatingWildcardsAsPatterns(
        string term, bool includesJohnson)
    {
        var roomType = CreateRoomType(new Property("Test Hotel", new DateOnly(2026, 12, 19), "America/Chicago"));
        var john = CreateReservation(roomType, CreateGuest("John", "Smith"), 12, 13);
        var johnson = CreateReservation(roomType, CreateGuest("Sam", "Johnson"), 13, 14);
        var literal = CreateReservation(roomType, CreateGuest("A%_!B", "Taylor"), 14, 15);
        await SaveAsync(john, johnson, literal);

        using var client = CreateClient();
        using var response = await client.GetAsync(RequestPath(roomType.PropertyId,
            $"{DateRange}&searchText={Uri.EscapeDataString(term)}"));

        Guid[] expected = term.Trim() switch
        {
            "" => [john.Id, johnson.Id, literal.Id],
            "%_!" => [literal.Id],
            _ when includesJohnson => [john.Id, johnson.Id],
            _ => [john.Id],
        };
        await AssertPageAsync(response, 1, 50, false, expected);
    }

    [Fact]
    public async Task SearchText_MatchesExactRoomOrGuestWithinTheFilteredPropertyBeforePagination()
    {
        var property = new Property("Test Hotel", new DateOnly(2026, 12, 19), "America/Chicago");
        var roomType = CreateRoomType(property);
        var otherProperty = new Property("Other Hotel", property.BusinessDate, property.TimeZoneId);
        var otherRoomType = CreateRoomType(otherProperty);
        var room = new Room("121", HousekeepingStatus.Clean, roomType, property);
        var longerRoom = new Room("1210", HousekeepingStatus.Clean, roomType, property);
        var matchingName = CreateReservation(roomType, CreateGuest("Desk", "121"), 12, 13);
        var matchingRoom = CreateReservation(roomType, CreateGuest("Avery", "Reed"), 13, 14, room: room);
        await SaveAsync(
            CreateReservation(roomType, CreateGuest("Pat", "Lake"), 11, 12, room: longerRoom),
            matchingName,
            matchingRoom,
            CreateReservation(roomType, CreateGuest("Desk", "121"), 14, 15, ReservationStatus.InHouse),
            CreateReservation(roomType, CreateGuest("Desk", "121"), 22, 23),
            CreateReservation(otherRoomType, CreateGuest("Desk", "121"), 10, 11));

        using var client = CreateClient();
        var query = $"{DateRange}&statuses=Upcoming&searchText=121&pageSize=1";
        using var first = await client.GetAsync(RequestPath(property.Id, query));
        using var second = await client.GetAsync(RequestPath(property.Id, $"{query}&page=2"));

        var firstPage = await AssertPageAsync(first, 1, 1, true, matchingName.Id);
        var secondPage = await AssertPageAsync(second, 2, 1, false, matchingRoom.Id);
        Assert.Equal("Desk 121", firstPage.GetProperty("items")[0].GetProperty("guestName").GetString());
        Assert.Equal(JsonValueKind.Null, firstPage.GetProperty("items")[0].GetProperty("roomNumber").ValueKind);
        Assert.Equal("Avery Reed", secondPage.GetProperty("items")[0].GetProperty("guestName").GetString());
        Assert.Equal("121", secondPage.GetProperty("items")[0].GetProperty("roomNumber").GetString());
    }

    [Fact]
    public async Task ConfirmationLookup_FindsOlderCancelledStayOnlyAtItsProperty()
    {
        var property = new Property("Test Hotel", new DateOnly(2026, 12, 19), "America/Chicago");
        var otherProperty = new Property("Other Hotel", property.BusinessDate, "America/Chicago");
        var reservation = CreateReservation(CreateRoomType(property), CreateGuest(), 3, 4,
            ReservationStatus.Cancelled);
        await SaveAsync(reservation, otherProperty);

        using var client = CreateClient();
        using var response = await client.GetAsync(
            $"/properties/{property.Id}/reservations/by-confirmation/{reservation.ConfirmationCode.ToLowerInvariant()}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(reservation.Id, body.GetProperty("id").GetGuid());
        Assert.Equal(reservation.ConfirmationCode, body.GetProperty("confirmationCode").GetString());

        using var wrongProperty = await client.GetAsync(
            $"/properties/{otherProperty.Id}/reservations/by-confirmation/{reservation.ConfirmationCode}");
        Assert.Equal(HttpStatusCode.NotFound, wrongProperty.StatusCode);

        using var invalid = await client.GetAsync($"/properties/{property.Id}/reservations/by-confirmation/R123");
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task MembershipFilter_MatchesOnlyRequestedMembership(bool searchByNumber)
    {
        var property = new Property("Test Hotel", new DateOnly(2026, 12, 19), "America/Chicago");
        var roomType = CreateRoomType(property);
        var matchingGuest = CreateGuest();
        var otherMember = CreateGuest();
        var membership = new Membership(MembershipTier.Gold, matchingGuest);
        var otherMembership = new Membership(MembershipTier.Gold, otherMember);
        var matching = CreateReservation(roomType, matchingGuest);
        await SaveAsync(membership, otherMembership, matching,
            CreateReservation(roomType, otherMember),
            CreateReservation(roomType, CreateGuest()));

        using var client = CreateClient();
        var filter = searchByNumber
            ? $"membershipNumber={membership.MembershipNumber.ToLowerInvariant()}"
            : $"membershipId={membership.Id}";
        using var response = await client.GetAsync(RequestPath(property.Id, $"{DateRange}&{filter}"));

        await AssertPageAsync(response, 1, 50, false, matching.Id);
    }

    [Theory]
    [InlineData("Upcoming", "Cancelled")]
    [InlineData("10", "40")]
    public async Task Statuses_BindsRepeatedParametersAndMatchesEitherStatus(string first, string second)
    {
        var property = new Property("Test Hotel", new DateOnly(2026, 12, 19), "America/Chicago");
        var roomType = CreateRoomType(property);
        var guest = CreateGuest();
        var upcoming = CreateReservation(roomType, guest, 12, 13);
        var cancelled = CreateReservation(roomType, guest, 13, 14, ReservationStatus.Cancelled);
        await SaveAsync(upcoming, cancelled,
            CreateReservation(roomType, guest, status: ReservationStatus.InHouse));

        using var client = CreateClient();
        using var response = await client.GetAsync(
            RequestPath(property.Id, $"{DateRange}&statuses={first}&statuses={second}"));

        var body = await AssertPageAsync(response, 1, 50, false, upcoming.Id, cancelled.Id);
        Assert.Equal("Upcoming", body.GetProperty("items")[0].GetProperty("reservationStatus").GetString());
        Assert.Equal("Cancelled", body.GetProperty("items")[1].GetProperty("reservationStatus").GetString());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GuestNameSort_UsesLastThenFirstName(bool descending)
    {
        var property = new Property("Test Hotel", new DateOnly(2026, 12, 19), "America/Chicago");
        var roomType = CreateRoomType(property);
        var zoeAdams = CreateReservation(roomType, CreateGuest("Zoe", "Adams"), 12, 13);
        var amyBrown = CreateReservation(roomType, CreateGuest("Amy", "Brown"), 13, 14);
        var benBrown = CreateReservation(roomType, CreateGuest("Ben", "Brown"), 14, 15);
        await SaveAsync(benBrown, zoeAdams, amyBrown);
        Guid[] expected = descending
            ? [benBrown.Id, amyBrown.Id, zoeAdams.Id]
            : [zoeAdams.Id, amyBrown.Id, benBrown.Id];

        using var client = CreateClient();
        using var response = await client.GetAsync(
            RequestPath(property.Id, $"{DateRange}&orderBy=GuestName&descending={descending}"));

        await AssertPageAsync(response, 1, 50, false, expected);
    }

    [Theory]
    [InlineData("DateOut")]
    [InlineData("1")]
    public async Task DateOutSort_CanBeDescending(string orderBy)
    {
        var property = new Property("Test Hotel", new DateOnly(2026, 12, 19), "America/Chicago");
        var roomType = CreateRoomType(property);
        var guest = CreateGuest();
        var earlyCheckout = CreateReservation(roomType, guest, 13, 14);
        var lateCheckout = CreateReservation(roomType, guest, 12, 16);
        await SaveAsync(earlyCheckout, lateCheckout);

        using var client = CreateClient();
        using var response = await client.GetAsync(
            RequestPath(property.Id, $"{DateRange}&orderBy={orderBy}&descending=true"));

        await AssertPageAsync(response, 1, 50, false, lateCheckout.Id, earlyCheckout.Id);
    }

    [Fact]
    public void UndefinedSortAndStatuses_AreRejectedByQueryValidator()
    {
        var query = new SearchPropertyReservationsQuery(
            Guid.CreateVersion7(), new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 20),
            Statuses: [ReservationStatus.Upcoming, (ReservationStatus)999],
            OrderBy: (ReservationsOrderBy)999);

        var result = new SearchPropertyReservationsQueryValidator().Validate(query);

        Assert.Contains(result.Errors, error => error.PropertyName == "OrderBy");
        Assert.Contains(result.Errors, error => error.PropertyName == "Statuses[1]");
    }

    [Theory]
    [InlineData("startDate=2026-12-20&endDate=2026-12-10", "")]
    [InlineData("startDate=2026-12-10&endDate=2026-12-20&dateFilter=999", "dateFilter")]
    [InlineData(DateRange + "&page=0", "page")]
    [InlineData(DateRange + "&pageSize=0", "pageSize")]
    [InlineData(DateRange + "&pageSize=101", "pageSize")]
    [InlineData(DateRange + "&page=2147483647&pageSize=2", "page")]
    public async Task InvalidQuery_ReturnsValidationProblem(string query, string field)
    {
        using var client = CreateClient();
        using var response = await client.GetAsync(RequestPath(Guid.CreateVersion7(), query));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEmpty(body.GetProperty("errors").GetProperty(field).EnumerateArray());
    }

    [Theory]
    [InlineData("view=Unknown")]
    [InlineData("view=Today&statuses=Upcoming")]
    [InlineData("view=Today&startDate=2026-12-10&endDate=2026-12-20")]
    [InlineData("view=Upcoming&dateFilter=DateOut")]
    public async Task InvalidNamedViewFilters_ReturnBadRequest(string query)
    {
        using var client = CreateClient();
        using var response = await client.GetAsync(RequestPath(Guid.CreateVersion7(), query));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("startDate=2026-12-10")]
    [InlineData("endDate=2026-12-20")]
    [InlineData("startDate=invalid&endDate=2026-12-20")]
    [InlineData("startDate=2026-12-10&endDate=invalid")]
    public async Task MissingOrMalformedDate_ReturnsBadRequest(string query)
    {
        using var client = CreateClient();
        using var response = await client.GetAsync(RequestPath(Guid.CreateVersion7(), query));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static string RequestPath(Guid propertyId, string query) =>
        $"/properties/{propertyId}/reservations?{query}";

    private HttpClient CreateClient() =>
        fixture.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

    private async Task SaveAsync(params object[] entities)
    {
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        db.AddRange(entities);
        await db.SaveChangesAsync();
    }

    private static async Task<JsonElement> AssertPageAsync(
        HttpResponseMessage response, int page, int pageSize, bool hasNextPage, params Guid[] ids)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(ids,
            body.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()).ToArray());
        Assert.Equal(page, body.GetProperty("page").GetInt32());
        Assert.Equal(pageSize, body.GetProperty("pageSize").GetInt32());
        Assert.Equal(hasNextPage, body.GetProperty("hasNextPage").GetBoolean());
        return body;
    }

    private static RoomType CreateRoomType(Property property) =>
        new(property, "King", "One king bed", 2);

    private static Guest CreateGuest(string firstName = "Jane", string lastName = "Doe") =>
        new(new Name(firstName, lastName),
            new ContactInfo(null, null, new EmailAddress($"{Guid.NewGuid():N}@example.com")));

    private static Reservation CreateReservation(
        RoomType roomType, Guest guest, int checkInDay = 12, int checkOutDay = 13,
        ReservationStatus status = ReservationStatus.Upcoming, Room? room = null)
    {
        var dateIn = new DateOnly(2026, 12, checkInDay);
        var dateOut = new DateOnly(2026, 12, checkOutDay);
        var rates = Enumerable.Range(0, checkOutDay - checkInDay).Select(day => new Rate
        {
            Date = dateIn.AddDays(day),
            Money = new Money { Amount = 125m, Currency = "USD" }
        }).ToArray();

        if (status == ReservationStatus.InHouse && room is null)
        {
            room = new Room($"In house {Guid.NewGuid():N}"[..20], HousekeepingStatus.Clean, roomType, roomType.Property);
        }

        return new Reservation(guest, roomType, dateIn, dateOut, rates, status, room);
    }
}
