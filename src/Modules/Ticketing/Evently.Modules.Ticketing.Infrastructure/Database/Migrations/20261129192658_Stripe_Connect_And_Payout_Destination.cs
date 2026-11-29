using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Evently.Modules.Ticketing.Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class Stripe_Connect_And_Payout_Destination : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<decimal>(
            name: "platform_fee_collected",
            schema: "ticketing",
            table: "payments",
            type: "numeric",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "external_account_id",
            schema: "ticketing",
            table: "payment_connections",
            type: "character varying(64)",
            maxLength: 64,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "payout_destination",
            schema: "ticketing",
            table: "payment_connections",
            type: "character varying(160)",
            maxLength: 160,
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "webhook_auto_registered",
            schema: "ticketing",
            table: "payment_connections",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.CreateIndex(
            name: "ix_payment_connections_external_account_id",
            schema: "ticketing",
            table: "payment_connections",
            column: "external_account_id",
            filter: "external_account_id IS NOT NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_payment_connections_external_account_id",
            schema: "ticketing",
            table: "payment_connections");

        migrationBuilder.DropColumn(
            name: "platform_fee_collected",
            schema: "ticketing",
            table: "payments");

        migrationBuilder.DropColumn(
            name: "external_account_id",
            schema: "ticketing",
            table: "payment_connections");

        migrationBuilder.DropColumn(
            name: "payout_destination",
            schema: "ticketing",
            table: "payment_connections");

        migrationBuilder.DropColumn(
            name: "webhook_auto_registered",
            schema: "ticketing",
            table: "payment_connections");
    }
}
