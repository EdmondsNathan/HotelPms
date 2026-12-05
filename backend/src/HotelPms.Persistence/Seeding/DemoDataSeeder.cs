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
            """);

        await transaction.CommitAsync();
    }
}
