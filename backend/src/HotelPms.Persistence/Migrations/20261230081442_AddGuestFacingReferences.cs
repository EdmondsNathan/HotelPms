using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HotelPms.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261230081442_AddGuestFacingReferences : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateSequence(
            name: "MembershipNumbers",
            startValue: 100001L);

        migrationBuilder.AddColumn<string>(
            name: "ConfirmationCode",
            table: "Reservations",
            type: "character varying(9)",
            maxLength: 9,
            nullable: false,
            defaultValueSql: "'R' || lpad(((('x' || left(replace(gen_random_uuid()::text, '-', ''), 12))::bit(48)::bigint) % 100000000)::text, 8, '0')");

        migrationBuilder.AddColumn<string>(
            name: "MembershipNumber",
            table: "Memberships",
            type: "character varying(20)",
            maxLength: 20,
            nullable: false,
            defaultValueSql: "'M' || nextval('\"MembershipNumbers\"')::text");

        migrationBuilder.CreateIndex(
            name: "IX_Reservations_ConfirmationCode",
            table: "Reservations",
            column: "ConfirmationCode",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Memberships_MembershipNumber",
            table: "Memberships",
            column: "MembershipNumber",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Reservations_ConfirmationCode",
            table: "Reservations");

        migrationBuilder.DropIndex(
            name: "IX_Memberships_MembershipNumber",
            table: "Memberships");

        migrationBuilder.DropColumn(
            name: "ConfirmationCode",
            table: "Reservations");

        migrationBuilder.DropColumn(
            name: "MembershipNumber",
            table: "Memberships");

        migrationBuilder.DropSequence(
            name: "MembershipNumbers");
    }
}
