using HotelPms.Domain.Enums;
using HotelPms.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace HotelPms.Persistence.Seeding;

public static class DemoDataSeeder
{
    public static async Task SeedAsync(HotelPmsDbContext db)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        // Keep these IDs in sync with the sample in HotelPms.Api.http.
        await db.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO "Properties" ("Id", "Name", "BusinessDate", "TimeZoneId")
            VALUES ('10000000-0000-4000-8000-000000000001', 'Demo Hotel', DATE '2026-12-19', 'America/Chicago')
            ON CONFLICT ("Id") DO NOTHING;

            INSERT INTO "RoomTypes" ("Id", "PropertyId", "Name", "Description", "MaxOccupancy")
            VALUES ('10000000-0000-4000-8000-000000000002',
                    '10000000-0000-4000-8000-000000000001', 'King', 'One king bed', 2)
            ON CONFLICT ("Id") DO NOTHING;

            INSERT INTO "Guests" ("Id", "Name_FirstName", "Name_LastName", "ContactInfo_EmailAddress")
            VALUES ('10000000-0000-4000-8000-000000000003', 'Jane', 'Doe', 'jane.doe@example.com'),
                   ('10000000-0000-4000-8000-000000000006', 'Alex', 'Doe', 'alex.doe@example.com'),
                   ('10000000-0000-4000-8000-000000000007', 'Maya', 'Patel', 'maya.patel@example.com'),
                   ('10000000-0000-4000-8000-000000000008', 'Sofia', 'Rivera', 'sofia.rivera@example.com')
            ON CONFLICT ("Id") DO NOTHING;

            INSERT INTO "Rooms" ("Id", "PropertyId", "RoomTypeId", "RoomNumber", "HousekeepingStatus")
            VALUES ('10000000-0000-4000-8000-000000000005',
                    '10000000-0000-4000-8000-000000000001',
                    '10000000-0000-4000-8000-000000000002', '101', {(int)HousekeepingStatus.Dirty})
            ON CONFLICT ("Id") DO NOTHING;

            WITH seeded_reservation AS (
                INSERT INTO "Reservations"
                    ("Id", "GuestId", "RoomTypeId", "DateIn", "DateOut", "ReservationStatus")
                VALUES ('10000000-0000-4000-8000-000000000004',
                        '10000000-0000-4000-8000-000000000003',
                        '10000000-0000-4000-8000-000000000002',
                        DATE '2026-12-12', DATE '2026-12-13', {(int)ReservationStatus.Upcoming}),
                       ('10000000-0000-4000-8000-000000000009',
                        '10000000-0000-4000-8000-000000000006',
                        '10000000-0000-4000-8000-000000000002',
                        DATE '2026-12-10', DATE '2026-12-14', {(int)ReservationStatus.CheckedOut}),
                       ('10000000-0000-4000-8000-000000000010',
                        '10000000-0000-4000-8000-000000000007',
                        '10000000-0000-4000-8000-000000000002',
                        DATE '2026-12-19', DATE '2026-12-21', {(int)ReservationStatus.Upcoming}),
                       ('10000000-0000-4000-8000-000000000011',
                        '10000000-0000-4000-8000-000000000008',
                        '10000000-0000-4000-8000-000000000002',
                        DATE '2026-12-27', DATE '2026-12-30', {(int)ReservationStatus.Cancelled})
                ON CONFLICT ("Id") DO NOTHING
                RETURNING "Id", "DateIn", "DateOut"
            )
            INSERT INTO "ReservationRates" ("ReservationId", "Date", "Money_Amount", "Money_Currency")
            SELECT "Id", "DateIn" + night_offset, 50.00, 'USD'
            FROM seeded_reservation
            CROSS JOIN LATERAL generate_series(0, "DateOut" - "DateIn" - 1) AS nights(night_offset);
            """);

        await transaction.CommitAsync();
    }
}
