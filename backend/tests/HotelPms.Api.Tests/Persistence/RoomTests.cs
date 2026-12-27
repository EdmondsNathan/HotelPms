using HotelPms.Domain.Entities;
using HotelPms.Domain.Enums;
using HotelPms.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HotelPms.Api.Tests.Persistence;

[Collection("PostgreSQL integration tests")]
public class RoomTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task RoomNumber_CanBeReusedAtDifferentProperties()
    {
        var firstRoom = CreateRoom(" 101A ");
        var secondRoom = CreateRoom("101A");
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        db.Rooms.AddRange(firstRoom, secondRoom);
        await db.SaveChangesAsync();

        var saved = await db.Rooms.AsNoTracking()
            .Where(room => room.Id == firstRoom.Id || room.Id == secondRoom.Id)
            .ToListAsync();
        Assert.Equal(2, saved.Count);
        Assert.All(saved, room => Assert.Equal("101A", room.RoomNumber));
    }

    [Fact]
    public async Task DuplicateRoomNumberAtSameProperty_IsRejected()
    {
        var firstRoom = CreateRoom("101A");
        var secondRoomType = new RoomType(firstRoom.Property, "Queen", "One queen bed", 2);
        var secondRoom = new Room("101A", HousekeepingStatus.Clean, secondRoomType, firstRoom.Property);
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
        db.Rooms.Add(firstRoom);
        await db.SaveChangesAsync();

        db.Rooms.Add(secondRoom);
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    private static Room CreateRoom(string roomNumber)
    {
        var property = new Property("Test Hotel", new DateOnly(2026, 12, 19), "America/Chicago");
        var roomType = new RoomType(property, "King", "One king bed", 2);
        return new Room(roomNumber, HousekeepingStatus.Clean, roomType, property);
    }
}
