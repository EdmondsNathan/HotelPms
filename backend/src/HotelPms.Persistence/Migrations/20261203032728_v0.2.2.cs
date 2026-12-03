using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HotelPms.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261203032728_v022 : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameColumn(
            name: "ScheduledDate",
            table: "MaintenanceRecords",
            newName: "ScheduledStartDate");

        migrationBuilder.AddColumn<Guid>(
            name: "PropertyId",
            table: "RoomTypes",
            type: "uuid",
            nullable: false,
            defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

        migrationBuilder.AddColumn<bool>(
            name: "BlocksRoom",
            table: "MaintenanceRecords",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<DateOnly>(
            name: "ScheduledEndDate",
            table: "MaintenanceRecords",
            type: "date",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_RoomTypes_PropertyId",
            table: "RoomTypes",
            column: "PropertyId");

        migrationBuilder.AddCheckConstraint(
            name: "CK_RoomTypes_MaxOccupancy_Positive",
            table: "RoomTypes",
            sql: "\"MaxOccupancy\" > 0");

        migrationBuilder.AddForeignKey(
            name: "FK_RoomTypes_Properties_PropertyId",
            table: "RoomTypes",
            column: "PropertyId",
            principalTable: "Properties",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_RoomTypes_Properties_PropertyId",
            table: "RoomTypes");

        migrationBuilder.DropIndex(
            name: "IX_RoomTypes_PropertyId",
            table: "RoomTypes");

        migrationBuilder.DropCheckConstraint(
            name: "CK_RoomTypes_MaxOccupancy_Positive",
            table: "RoomTypes");

        migrationBuilder.DropColumn(
            name: "PropertyId",
            table: "RoomTypes");

        migrationBuilder.DropColumn(
            name: "BlocksRoom",
            table: "MaintenanceRecords");

        migrationBuilder.DropColumn(
            name: "ScheduledEndDate",
            table: "MaintenanceRecords");

        migrationBuilder.RenameColumn(
            name: "ScheduledStartDate",
            table: "MaintenanceRecords",
            newName: "ScheduledDate");
    }
}
