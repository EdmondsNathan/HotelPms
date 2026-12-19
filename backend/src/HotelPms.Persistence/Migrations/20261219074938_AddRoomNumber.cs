using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HotelPms.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261219074938_AddRoomNumber : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Rooms_PropertyId",
            table: "Rooms");

        migrationBuilder.AddColumn<string>(
            name: "RoomNumber",
            table: "Rooms",
            type: "character varying(20)",
            maxLength: 20,
            nullable: true);

        migrationBuilder.Sql(
            """
            WITH numbered_rooms AS (
                SELECT "Id", ROW_NUMBER() OVER (PARTITION BY "PropertyId" ORDER BY "Id") AS room_number
                FROM "Rooms"
            )
            UPDATE "Rooms" AS room
            SET "RoomNumber" = numbered_rooms.room_number::text
            FROM numbered_rooms
            WHERE room."Id" = numbered_rooms."Id";
            """);

        migrationBuilder.AlterColumn<string>(
            name: "RoomNumber",
            table: "Rooms",
            type: "character varying(20)",
            maxLength: 20,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(20)",
            oldMaxLength: 20,
            oldNullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Rooms_PropertyId_RoomNumber",
            table: "Rooms",
            columns: new[] { "PropertyId", "RoomNumber" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Rooms_PropertyId_RoomNumber",
            table: "Rooms");

        migrationBuilder.DropColumn(
            name: "RoomNumber",
            table: "Rooms");

        migrationBuilder.CreateIndex(
            name: "IX_Rooms_PropertyId",
            table: "Rooms",
            column: "PropertyId");
    }
}
