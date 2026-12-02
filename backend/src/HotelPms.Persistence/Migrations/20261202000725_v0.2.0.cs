using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HotelPms.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261202000725_v020 : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameColumn(
            name: "LastName",
            table: "Guests",
            newName: "Name_LastName");

        migrationBuilder.RenameColumn(
            name: "FirstName",
            table: "Guests",
            newName: "Name_FirstName");

        migrationBuilder.RenameColumn(
            name: "LastName",
            table: "Employees",
            newName: "Name_LastName");

        migrationBuilder.RenameColumn(
            name: "FirstName",
            table: "Employees",
            newName: "Name_FirstName");

        migrationBuilder.AddCheckConstraint(
            name: "CK_Guests_ContactInfo_AtLeastOneRequired",
            table: "Guests",
            sql: "(\"ContactInfo_Address_Line1\" IS NOT NULL \n OR \"ContactInfo_PhoneNumber\" IS NOT NULL \n OR \"ContactInfo_EmailAddress\" IS NOT NULL)");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_Guests_ContactInfo_AtLeastOneRequired",
            table: "Guests");

        migrationBuilder.RenameColumn(
            name: "Name_LastName",
            table: "Guests",
            newName: "LastName");

        migrationBuilder.RenameColumn(
            name: "Name_FirstName",
            table: "Guests",
            newName: "FirstName");

        migrationBuilder.RenameColumn(
            name: "Name_LastName",
            table: "Employees",
            newName: "LastName");

        migrationBuilder.RenameColumn(
            name: "Name_FirstName",
            table: "Employees",
            newName: "FirstName");
    }
}
