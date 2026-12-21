using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HotelPms.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261221202100_AddPropertyBusinessDate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateOnly>(
            name: "BusinessDate",
            table: "Properties",
            type: "date",
            nullable: true);

        // Initialize Existing Properties
        migrationBuilder.Sql("UPDATE \"Properties\" SET \"BusinessDate\" = (NOW() AT TIME ZONE 'UTC')::date;");

        // Require Business Date
        migrationBuilder.AlterColumn<DateOnly>(
            name: "BusinessDate",
            table: "Properties",
            type: "date",
            nullable: false,
            oldClrType: typeof(DateOnly),
            oldType: "date",
            oldNullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "BusinessDate",
            table: "Properties");
    }
}
