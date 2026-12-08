using HotelPms.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace HotelPms.Persistence.Seeding;

public static class DemoDataSeeder
{
    public static async Task SeedAsync(HotelPmsDbContext db)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        // Keep these IDs in sync with the sample in HotelPms.Api.http.
        await db.Database.ExecuteSqlRawAsync(
            """
            INSERT INTO "Properties" ("Id", "Name")
            VALUES ('10000000-0000-4000-8000-000000000001', 'Demo Hotel')
            ON CONFLICT ("Id") DO NOTHING;

            INSERT INTO "RoomTypes" ("Id", "PropertyId", "Name", "Description", "MaxOccupancy")
            VALUES ('10000000-0000-4000-8000-000000000002',
                    '10000000-0000-4000-8000-000000000001', 'King', 'One king bed', 2)
            ON CONFLICT ("Id") DO NOTHING;

            INSERT INTO "Guests" ("Id", "Name_FirstName", "Name_LastName", "ContactInfo_EmailAddress")
            VALUES ('10000000-0000-4000-8000-000000000003', 'Jane', 'Doe', 'jane.doe@example.com')
            ON CONFLICT ("Id") DO NOTHING;

            INSERT INTO "Rooms" ("Id", "PropertyId", "RoomTypeId", "HousekeepingStatus")
            VALUES ('10000000-0000-4000-8000-000000000005',
                    '10000000-0000-4000-8000-000000000001',
                    '10000000-0000-4000-8000-000000000002', 0)
            ON CONFLICT ("Id") DO NOTHING;

            WITH seeded_reservation AS (
                INSERT INTO "Reservations"
                    ("Id", "GuestId", "RoomTypeId", "DateIn", "DateOut", "ReservationStatus")
                VALUES ('10000000-0000-4000-8000-000000000004',
                        '10000000-0000-4000-8000-000000000003',
                        '10000000-0000-4000-8000-000000000002',
                        DATE '2026-12-12', DATE '2026-12-13', 0)
                ON CONFLICT ("Id") DO NOTHING
                RETURNING "Id", "DateIn"
            )
            INSERT INTO "ReservationRates" ("ReservationId", "Date", "Money_Amount", "Money_Currency")
            SELECT "Id", "DateIn", 50.00, 'USD' FROM seeded_reservation;
            """);

        await transaction.CommitAsync();
    }
}
