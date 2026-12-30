using HotelPms.Domain.Enums;
using HotelPms.Persistence.Context;
using HotelPms.Persistence.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HotelPms.Api.Tests.Persistence;

[Collection("PostgreSQL integration tests")]
public class DemoDataSeederTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task HistoricalDemoStaysHaveRoomsOnFreshAndRepeatedSeeding()
    {
        var firstStay = DemoId(4);
        var secondStay = DemoId(9);
        var alternateRoom = DemoId(16);
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();

        await DemoDataSeeder.SeedAsync(db);
        var code = await ConfirmationCodeAsync();
        var memberNumber = await MembershipNumberAsync();
        Assert.Matches("^R[0-9]{8}$", code);
        Assert.Matches("^M[0-9]{6,19}$", memberNumber);

        await AssertRoomAsync(firstStay, DemoId(5));
        await AssertRoomAsync(secondStay, DemoId(15));

        // Reproduce an older fixture and a room assignment that staff already corrected.
        await db.Reservations.Where(reservation => reservation.Id == firstStay)
            .ExecuteUpdateAsync(setters => setters.SetProperty(reservation => reservation.RoomId, (Guid?)null));
        await db.Reservations.Where(reservation => reservation.Id == secondStay)
            .ExecuteUpdateAsync(setters => setters.SetProperty(reservation => reservation.RoomId, (Guid?)alternateRoom));

        await DemoDataSeeder.SeedAsync(db);

        await AssertRoomAsync(firstStay, DemoId(5));
        await AssertRoomAsync(secondStay, alternateRoom);
        Assert.Equal(code, await ConfirmationCodeAsync());
        Assert.Equal(memberNumber, await MembershipNumberAsync());

        Task<string> ConfirmationCodeAsync() => db.Reservations.Where(r => r.Id == firstStay)
            .Select(r => r.ConfirmationCode).SingleAsync();

        Task<string> MembershipNumberAsync() => db.Memberships.Where(m => m.GuestId == DemoId(3))
            .Select(m => m.MembershipNumber).SingleAsync();

        async Task AssertRoomAsync(Guid stayId, Guid roomId)
        {
            var stay = await db.Reservations.AsNoTracking().SingleAsync(reservation => reservation.Id == stayId);
            Assert.Equal(ReservationStatus.CheckedOut, stay.ReservationStatus);
            Assert.Equal(roomId, stay.RoomId);
        }
    }

    private static Guid DemoId(int id) => Guid.Parse($"10000000-0000-4000-8000-{id:D12}");
}
