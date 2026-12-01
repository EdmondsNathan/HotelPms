using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HotelPms.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261201001537_DatabaseV010 : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Memberships_Guests_GuestId",
            table: "Memberships");

        migrationBuilder.AddColumn<Guid>(
            name: "PropertyId",
            table: "Rooms",
            type: "uuid",
            nullable: false,
            defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

        migrationBuilder.AddColumn<Guid>(
            name: "PropertyId",
            table: "Reservations",
            type: "uuid",
            nullable: false,
            defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

        migrationBuilder.AddColumn<Guid>(
            name: "RoomId",
            table: "Reservations",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "PropertyId",
            table: "Employees",
            type: "uuid",
            nullable: false,
            defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

        migrationBuilder.CreateTable(
            name: "Properties",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Properties", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Rooms_PropertyId",
            table: "Rooms",
            column: "PropertyId");

        migrationBuilder.CreateIndex(
            name: "IX_Reservations_PropertyId",
            table: "Reservations",
            column: "PropertyId");

        migrationBuilder.CreateIndex(
            name: "IX_Reservations_RoomId",
            table: "Reservations",
            column: "RoomId");

        migrationBuilder.CreateIndex(
            name: "IX_Employees_PropertyId",
            table: "Employees",
            column: "PropertyId");

        migrationBuilder.AddForeignKey(
            name: "FK_Employees_Properties_PropertyId",
            table: "Employees",
            column: "PropertyId",
            principalTable: "Properties",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Memberships_Guests_GuestId",
            table: "Memberships",
            column: "GuestId",
            principalTable: "Guests",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Reservations_Properties_PropertyId",
            table: "Reservations",
            column: "PropertyId",
            principalTable: "Properties",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Reservations_Rooms_RoomId",
            table: "Reservations",
            column: "RoomId",
            principalTable: "Rooms",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Rooms_Properties_PropertyId",
            table: "Rooms",
            column: "PropertyId",
            principalTable: "Properties",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Employees_Properties_PropertyId",
            table: "Employees");

        migrationBuilder.DropForeignKey(
            name: "FK_Memberships_Guests_GuestId",
            table: "Memberships");

        migrationBuilder.DropForeignKey(
            name: "FK_Reservations_Properties_PropertyId",
            table: "Reservations");

        migrationBuilder.DropForeignKey(
            name: "FK_Reservations_Rooms_RoomId",
            table: "Reservations");

        migrationBuilder.DropForeignKey(
            name: "FK_Rooms_Properties_PropertyId",
            table: "Rooms");

        migrationBuilder.DropTable(
            name: "Properties");

        migrationBuilder.DropIndex(
            name: "IX_Rooms_PropertyId",
            table: "Rooms");

        migrationBuilder.DropIndex(
            name: "IX_Reservations_PropertyId",
            table: "Reservations");

        migrationBuilder.DropIndex(
            name: "IX_Reservations_RoomId",
            table: "Reservations");

        migrationBuilder.DropIndex(
            name: "IX_Employees_PropertyId",
            table: "Employees");

        migrationBuilder.DropColumn(
            name: "PropertyId",
            table: "Rooms");

        migrationBuilder.DropColumn(
            name: "PropertyId",
            table: "Reservations");

        migrationBuilder.DropColumn(
            name: "RoomId",
            table: "Reservations");

        migrationBuilder.DropColumn(
            name: "PropertyId",
            table: "Employees");

        migrationBuilder.AddForeignKey(
            name: "FK_Memberships_Guests_GuestId",
            table: "Memberships",
            column: "GuestId",
            principalTable: "Guests",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }
}
