using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1861 // Prefer 'static readonly' fields over constant array arguments

namespace Evently.Modules.Ticketing.Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class Seller_Version_Order_Snapshot_Order_Limit : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {

        migrationBuilder.AddColumn<int>(
            name: "max_per_order",
            schema: "ticketing",
            table: "ticket_types",
            type: "integer",
            nullable: false,
            defaultValue: 10);

        migrationBuilder.AddColumn<string>(
            name: "accepted_agreement_version",
            schema: "ticketing",
            table: "sellers",
            type: "character varying(20)",
            maxLength: 20,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "time_zone",
            schema: "ticketing",
            table: "sellers",
            type: "character varying(64)",
            maxLength: 64,
            nullable: false,
            defaultValue: "UTC");

        migrationBuilder.AddColumn<string>(
            name: "seller_snapshot",
            schema: "ticketing",
            table: "orders",
            type: "jsonb",
            nullable: true);
    
        // Sellers that could sell had accepted the agreement in force (2026-11-29); keep them selling.
        migrationBuilder.Sql("UPDATE ticketing.sellers SET accepted_agreement_version = '2026-11-29' WHERE can_sell_paid_tickets;");

        // Same country defaults as Events uses for sellers recorded before time zones existed.
        migrationBuilder.Sql("""
            UPDATE ticketing.sellers
            SET time_zone = CASE country_code
                WHEN 'VN' THEN 'Asia/Ho_Chi_Minh' WHEN 'TH' THEN 'Asia/Bangkok' WHEN 'SG' THEN 'Asia/Singapore'
                WHEN 'JP' THEN 'Asia/Tokyo' WHEN 'KR' THEN 'Asia/Seoul' WHEN 'PH' THEN 'Asia/Manila'
                WHEN 'DE' THEN 'Europe/Berlin' WHEN 'FR' THEN 'Europe/Paris' WHEN 'NL' THEN 'Europe/Amsterdam'
                WHEN 'IT' THEN 'Europe/Rome' WHEN 'ES' THEN 'Europe/Madrid' WHEN 'GB' THEN 'Europe/London'
                ELSE 'UTC' END;
            """);

        migrationBuilder.DropColumn(
            name: "can_sell_paid_tickets",
            schema: "ticketing",
            table: "sellers");
}

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "max_per_order",
            schema: "ticketing",
            table: "ticket_types");

        migrationBuilder.DropColumn(
            name: "accepted_agreement_version",
            schema: "ticketing",
            table: "sellers");

        migrationBuilder.DropColumn(
            name: "time_zone",
            schema: "ticketing",
            table: "sellers");

        migrationBuilder.DropColumn(
            name: "seller_snapshot",
            schema: "ticketing",
            table: "orders");

        migrationBuilder.AddColumn<bool>(
            name: "can_sell_paid_tickets",
            schema: "ticketing",
            table: "sellers",
            type: "boolean",
            nullable: false,
            defaultValue: false);
    }
}
