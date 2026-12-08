using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HotelPms.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261207235327_RemoveReservationPropertyId : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Reservations_Properties_PropertyId",
            table: "Reservations");

        migrationBuilder.DropIndex(
            name: "IX_Reservations_PropertyId",
            table: "Reservations");

        migrationBuilder.DropColumn(
            name: "PropertyId",
            table: "Reservations");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "PropertyId",
            table: "Reservations",
            type: "uuid",
            nullable: true);

        migrationBuilder.Sql(
            """
            UPDATE "Reservations" AS reservation
            SET "PropertyId" = room_type."PropertyId"
            FROM "RoomTypes" AS room_type
            WHERE reservation."RoomTypeId" = room_type."Id";
            """);

        migrationBuilder.AlterColumn<Guid>(
            name: "PropertyId",
            table: "Reservations",
            type: "uuid",
            nullable: false,
            oldClrType: typeof(Guid),
            oldType: "uuid",
            oldNullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Reservations_PropertyId",
            table: "Reservations",
            column: "PropertyId");

        migrationBuilder.AddForeignKey(
            name: "FK_Reservations_Properties_PropertyId",
            table: "Reservations",
            column: "PropertyId",
            principalTable: "Properties",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }
}
