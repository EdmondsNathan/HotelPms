using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HotelPms.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261201003417_ReservationToRoomTypeRelation : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "RoomTypeId",
            table: "Reservations",
            type: "uuid",
            nullable: false,
            defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

        migrationBuilder.CreateIndex(
            name: "IX_Reservations_RoomTypeId",
            table: "Reservations",
            column: "RoomTypeId");

        migrationBuilder.AddForeignKey(
            name: "FK_Reservations_RoomTypes_RoomTypeId",
            table: "Reservations",
            column: "RoomTypeId",
            principalTable: "RoomTypes",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Reservations_RoomTypes_RoomTypeId",
            table: "Reservations");

        migrationBuilder.DropIndex(
            name: "IX_Reservations_RoomTypeId",
            table: "Reservations");

        migrationBuilder.DropColumn(
            name: "RoomTypeId",
            table: "Reservations");
    }
}
