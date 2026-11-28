using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HotelPms.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261128223323_AddEmployee : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropPrimaryKey(
            name: "PK_Employee",
            table: "Employee");

        migrationBuilder.RenameTable(
            name: "Employee",
            newName: "Employees");

        migrationBuilder.AlterColumn<string>(
            name: "LastName",
            table: "Employees",
            type: "character varying(100)",
            maxLength: 100,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "text");

        migrationBuilder.AlterColumn<string>(
            name: "FirstName",
            table: "Employees",
            type: "character varying(100)",
            maxLength: 100,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "text");

        migrationBuilder.AddPrimaryKey(
            name: "PK_Employees",
            table: "Employees",
            column: "Id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropPrimaryKey(
            name: "PK_Employees",
            table: "Employees");

        migrationBuilder.RenameTable(
            name: "Employees",
            newName: "Employee");

        migrationBuilder.AlterColumn<string>(
            name: "LastName",
            table: "Employee",
            type: "text",
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(100)",
            oldMaxLength: 100);

        migrationBuilder.AlterColumn<string>(
            name: "FirstName",
            table: "Employee",
            type: "text",
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(100)",
            oldMaxLength: 100);

        migrationBuilder.AddPrimaryKey(
            name: "PK_Employee",
            table: "Employee",
            column: "Id");
    }
}
