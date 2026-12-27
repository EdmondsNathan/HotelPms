using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HotelPms.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261227070833_AddPropertyTimeZone : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "TimeZoneId",
            table: "Properties",
            type: "text",
            nullable: true);

        // Backfill Known Properties
        migrationBuilder.Sql(
            """
            UPDATE "Properties"
            SET "TimeZoneId" = 'America/Chicago'
            WHERE "Id" = '10000000-0000-4000-8000-000000000001';

            DO $$
            BEGIN
                IF EXISTS (SELECT 1 FROM "Properties" WHERE "TimeZoneId" IS NULL) THEN
                    RAISE EXCEPTION 'Assign IANA time zones to existing properties before applying this migration.';
                END IF;
            END $$;
            """);

        // Require Time Zone
        migrationBuilder.AlterColumn<string>(
            name: "TimeZoneId",
            table: "Properties",
            type: "text",
            nullable: false,
            oldClrType: typeof(string),
            oldType: "text",
            oldNullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "TimeZoneId",
            table: "Properties");
    }
}
