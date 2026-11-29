using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1861 // Prefer 'static readonly' fields over constant array arguments

namespace Evently.Modules.Ticketing.Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class Sellers_Replica : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "sellers",
            schema: "ticketing",
            columns: table => new
            {
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                entity_type = table.Column<int>(type: "integer", nullable: false),
                legal_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                country_code = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                tax_id = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                address = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                billing_email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                vat_registered = table.Column<bool>(type: "boolean", nullable: false),
                can_sell_paid_tickets = table.Column<bool>(type: "boolean", nullable: false),
                changed_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_sellers", x => x.organization_id);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "sellers",
            schema: "ticketing");
    }
}
