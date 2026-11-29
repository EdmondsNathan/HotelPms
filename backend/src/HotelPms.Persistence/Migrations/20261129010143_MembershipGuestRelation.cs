using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HotelPms.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261129010143_MembershipGuestRelation : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "GuestId",
            table: "Memberships",
            type: "uuid",
            nullable: false,
            defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

        migrationBuilder.CreateTable(
            name: "Guests",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                FirstName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                LastName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                ContactInfo_PhoneNumber = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                ContactInfo_EmailAddress = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                ContactInfo_Address_Line1 = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                ContactInfo_Address_Line2 = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                ContactInfo_Address_City = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                ContactInfo_Address_Region = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                ContactInfo_Address_PostalCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                ContactInfo_Address_Country = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Guests", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Memberships_GuestId",
            table: "Memberships",
            column: "GuestId",
            unique: true);

        migrationBuilder.AddForeignKey(
            name: "FK_Memberships_Guests_GuestId",
            table: "Memberships",
            column: "GuestId",
            principalTable: "Guests",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Memberships_Guests_GuestId",
            table: "Memberships");

        migrationBuilder.DropTable(
            name: "Guests");

        migrationBuilder.DropIndex(
            name: "IX_Memberships_GuestId",
            table: "Memberships");

        migrationBuilder.DropColumn(
            name: "GuestId",
            table: "Memberships");
    }
}
