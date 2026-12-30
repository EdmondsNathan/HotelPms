using HotelPms.Domain.Enums;
using HotelPms.Persistence.Configurations.Entities;
using Npgsql;
using HotelPms.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace HotelPms.Persistence.Seeding;

public static class DemoDataSeeder
{
    public static async Task SeedAsync(HotelPmsDbContext db)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await SeedDemoDataAsync(db);
                return;
            }
            catch (PostgresException exception) when (
                attempt < 5 && ReservationConfiguration.IsConfirmationCodeCollision(exception))
            {
                // Retry the rolled-back seed transaction with fresh database-generated codes.
            }
        }
    }

    private static async Task SeedDemoDataAsync(HotelPmsDbContext db)
    {
        const string idPrefix = "10000000-0000-4000-8000-";
        var propertyId = Guid.Parse(idPrefix + "000000000001");
        var businessDate = new DateOnly(2026, 12, 19);

        await using var transaction = await db.Database.BeginTransactionAsync();

        // Repair original demo reservations that still match their seeded values.
        await db.Database.ExecuteSqlAsync(
            $"""
            UPDATE "Reservations"
            SET "ReservationStatus" = {(int)ReservationStatus.CheckedOut}
            WHERE "Id" = ({idPrefix} || '000000000004')::uuid
              AND "GuestId" = ({idPrefix} || '000000000003')::uuid
              AND "RoomTypeId" = ({idPrefix} || '000000000002')::uuid
              AND "RoomId" IS NULL
              AND "DateIn" = DATE '2026-12-12'
              AND "DateOut" = DATE '2026-12-13'
              AND "ReservationStatus" = {(int)ReservationStatus.Upcoming};

            UPDATE "Reservations"
            SET "ReservationStatus" = {(int)ReservationStatus.Upcoming}
            WHERE "Id" = ({idPrefix} || '000000000011')::uuid
              AND "GuestId" = ({idPrefix} || '000000000008')::uuid
              AND "RoomTypeId" = ({idPrefix} || '000000000002')::uuid
              AND "RoomId" IS NULL
              AND "DateIn" = DATE '2026-12-27'
              AND "DateOut" = DATE '2026-12-30'
              AND "ReservationStatus" = {(int)ReservationStatus.Cancelled}
              AND EXISTS (
                  SELECT 1 FROM "Properties"
                  WHERE "Id" = {propertyId} AND "BusinessDate" = {businessDate}
              )
              AND NOT EXISTS (
                  SELECT 1 FROM "RoomTypes"
                  WHERE "Id" = ({idPrefix} || '000000000014')::uuid
              );
            """);

        // Seed Demo Inventory
        await db.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO "Properties" ("Id", "Name", "BusinessDate", "TimeZoneId")
            VALUES ({propertyId}, 'Demo Hotel', {businessDate}, 'America/Chicago')
            ON CONFLICT ("Id") DO NOTHING;

            INSERT INTO "RoomTypes" ("Id", "PropertyId", "Name", "Description", "MaxOccupancy")
            SELECT ({idPrefix} || lpad(id::text, 12, '0'))::uuid, {propertyId}, name, description, occupancy
            FROM (VALUES
                (2, 'King', 'One king bed', 2),
                (12, 'Double Queen', 'Two queen beds', 4),
                (13, 'One-Bedroom Suite', 'One king bed and a separate living room', 3),
                (14, 'Studio', 'One queen bed and a kitchenette', 2)
            ) AS room_type(id, name, description, occupancy)
            ON CONFLICT ("Id") DO NOTHING;

            INSERT INTO "Rooms" ("Id", "PropertyId", "RoomTypeId", "RoomNumber", "HousekeepingStatus")
            SELECT ({idPrefix} || lpad(id::text, 12, '0'))::uuid, {propertyId},
                   ({idPrefix} || lpad(type_id::text, 12, '0'))::uuid, room_number, housekeeping
            FROM (VALUES
                (5, 2, '101', {(int)HousekeepingStatus.Dirty}),
                (15, 2, '102', {(int)HousekeepingStatus.Clean}),
                (16, 2, '103', {(int)HousekeepingStatus.Clean}),
                (17, 12, '201', {(int)HousekeepingStatus.Clean}),
                (18, 12, '202', {(int)HousekeepingStatus.Clean}),
                (19, 12, '203', {(int)HousekeepingStatus.Clean}),
                (20, 13, '301', {(int)HousekeepingStatus.Clean}),
                (21, 13, '302', {(int)HousekeepingStatus.Clean}),
                (22, 14, '401', {(int)HousekeepingStatus.Clean}),
                (23, 14, '402', {(int)HousekeepingStatus.Clean})
            ) AS room(id, type_id, room_number, housekeeping)
            ON CONFLICT ("Id") DO NOTHING;

            INSERT INTO "Guests" ("Id", "Name_FirstName", "Name_LastName", "ContactInfo_EmailAddress")
            SELECT ({idPrefix} || lpad(id::text, 12, '0'))::uuid, first_name, last_name,
                   lower(first_name || '.' || last_name || '@example.com')
            FROM (VALUES
                (3, 'Jane', 'Doe'),
                (6, 'Alex', 'Doe'),
                (7, 'Maya', 'Patel'),
                (8, 'Sofia', 'Rivera'),
                (24, 'Noah', 'Kim'),
                (25, 'Amara', 'Okafor'),
                (26, 'Liam', 'Chen'),
                (27, 'Elena', 'Garcia'),
                (28, 'Avery', 'Wilson'),
                (29, 'Samira', 'Haddad'),
                (30, 'Theo', 'Martin'),
                (31, 'Priya', 'Shah'),
                (32, 'Jordan', 'Reed'),
                (33, 'Inez', 'Santos'),
                (34, 'Miles', 'Brooks'),
                (35, 'Nina', 'Park'),
                (36, 'Owen', 'Clark'),
                (37, 'Leila', 'Wright')
            ) AS guest(id, first_name, last_name)
            ON CONFLICT ("Id") DO NOTHING;

            INSERT INTO "Memberships" ("Id", "GuestId", "MembershipTier")
            SELECT ({idPrefix} || '000000000055')::uuid, "Id", {(int)MembershipTier.Gold}
            FROM "Guests"
            WHERE "Id" = ({idPrefix} || '000000000003')::uuid
              AND NOT EXISTS (
                  SELECT 1 FROM "Memberships"
                  WHERE "GuestId" = ({idPrefix} || '000000000003')::uuid
              )
            ON CONFLICT DO NOTHING;
            """);

        // Assign rooms to historical demo stays that still match the original fixtures.
        await db.Database.ExecuteSqlAsync(
            $"""
            UPDATE "Reservations" AS reservation
            SET "RoomId" = room."Id"
            FROM (VALUES
                (4, 3,  5, DATE '2026-12-12', DATE '2026-12-13'),
                (9, 6, 15, DATE '2026-12-10', DATE '2026-12-14')
            ) AS fixture(reservation_id, guest_id, room_id, date_in, date_out)
            JOIN "Rooms" AS room
              ON room."Id" = ({idPrefix} || lpad(fixture.room_id::text, 12, '0'))::uuid
             AND room."PropertyId" = {propertyId}
             AND room."RoomTypeId" = ({idPrefix} || '000000000002')::uuid
            WHERE reservation."Id" = ({idPrefix} || lpad(fixture.reservation_id::text, 12, '0'))::uuid
              AND reservation."GuestId" = ({idPrefix} || lpad(fixture.guest_id::text, 12, '0'))::uuid
              AND reservation."RoomTypeId" = room."RoomTypeId"
              AND reservation."RoomId" IS NULL
              AND reservation."DateIn" = fixture.date_in
              AND reservation."DateOut" = fixture.date_out
              AND reservation."ReservationStatus" = {(int)ReservationStatus.CheckedOut};
            """);

        // Seed the December 19 Snapshot
        await db.Database.ExecuteSqlAsync(
            $"""
            WITH stays AS (
                SELECT ({idPrefix} || lpad(id::text, 12, '0'))::uuid AS reservation_id,
                       ({idPrefix} || lpad(guest_id::text, 12, '0'))::uuid AS guest_id,
                       ({idPrefix} || lpad(type_id::text, 12, '0'))::uuid AS room_type_id,
                       ({idPrefix} || lpad(room_id::text, 12, '0'))::uuid AS room_id,
                       make_date(2026, 12, arrival_day) AS date_in,
                       make_date(2026, 12, departure_day) AS date_out
                FROM (VALUES
                    -- Historical stays
                    (4,   3,  2,    5, 12, 13),
                    (9,   6,  2,   15, 10, 14),
                    (38, 24, 12,   17,  5,  8),
                    (39, 25, 13,   20, 16, 18),

                    -- December 19 departures
                    (40, 26,  2,    5, 16, 19),
                    (41, 27, 12,   17, 17, 19),
                    (42, 28, 13,   21, 18, 19),

                    -- December 19 arrivals still due in
                    (10,  7,  2, NULL, 19, 21),
                    (43, 29, 12, NULL, 19, 21),
                    (44, 30, 13, NULL, 19, 20),

                    -- In house and due out December 20 or later
                    (45, 31,  2,   15, 19, 20),
                    (46, 32, 12,   18, 18, 20),
                    (47, 33, 13,   20, 19, 22),
                    (48, 34, 14,   22, 18, 22),
                    (49, 35,  2,   16, 17, 23),
                    (55, 37, 12,   19, 19, 20),

                    -- December 20 arrivals and later December bookings
                    (50, 36,  2, NULL, 20, 22),
                    (51, 37, 12, NULL, 20, 23),
                    (52, 24, 13, NULL, 20, 24),
                    (53, 25, 12, NULL, 23, 26),
                    (11,  8,  2, NULL, 27, 30),
                    (54, 26, 14, NULL, 29, 31)
                ) AS stay(id, guest_id, type_id, room_id, arrival_day, departure_day)
            ), inserted AS (
                INSERT INTO "Reservations"
                    ("Id", "GuestId", "RoomTypeId", "RoomId", "DateIn", "DateOut", "ReservationStatus")
                SELECT reservation_id, guest_id, room_type_id, room_id, date_in, date_out,
                       CASE
                           WHEN date_out < property."BusinessDate" THEN {(int)ReservationStatus.CheckedOut}
                           WHEN date_in < property."BusinessDate" OR room_id IS NOT NULL THEN {(int)ReservationStatus.InHouse}
                           ELSE {(int)ReservationStatus.Upcoming}
                       END
                FROM stays
                JOIN "Properties" AS property ON property."Id" = {propertyId}
                WHERE property."BusinessDate" = {businessDate}
                ON CONFLICT ("Id") DO NOTHING
                RETURNING "Id", "DateIn", "DateOut"
            )
            INSERT INTO "ReservationRates" ("ReservationId", "Date", "Money_Amount", "Money_Currency")
            SELECT "Id", "DateIn" + night_offset, 50.00, 'USD'
            FROM inserted
            CROSS JOIN LATERAL generate_series(0, GREATEST(0, "DateOut" - "DateIn" - 1)) AS nights(night_offset);
            """);

        await transaction.CommitAsync();
    }
}
