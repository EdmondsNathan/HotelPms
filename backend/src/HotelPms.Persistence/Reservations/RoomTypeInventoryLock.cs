using HotelPms.Domain.Entities;
using HotelPms.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace HotelPms.Persistence.Reservations;

public sealed class RoomTypeInventoryLock(HotelPmsDbContext dbContext)
{
    public async Task<RoomType?> LockAsync(Guid roomTypeId, CancellationToken cancellationToken)
    {
        var roomTypes = await dbContext.RoomTypes
            .FromSql($"""
                SELECT *
                FROM "RoomTypes"
                WHERE "Id" = {roomTypeId}
                FOR UPDATE
                """)
            .ToListAsync(cancellationToken);

        return roomTypes.SingleOrDefault();
    }
}
