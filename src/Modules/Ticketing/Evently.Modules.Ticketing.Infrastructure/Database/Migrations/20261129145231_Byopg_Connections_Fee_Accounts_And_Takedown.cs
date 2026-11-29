using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1861 // Prefer 'static readonly' fields over constant array arguments

namespace Evently.Modules.Ticketing.Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class Byopg_Connections_Fee_Accounts_And_Takedown : Migration
{
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "checkout_url",
                schema: "ticketing",
                table: "payments",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "payment_connection_id",
                schema: "ticketing",
                table: "payments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "qr_code_data",
                schema: "ticketing",
                table: "payments",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "takedown_notice",
                schema: "ticketing",
                table: "events",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "taken_down",
                schema: "ticketing",
                table: "events",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "fee_settlements",
                schema: "ticketing",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    source = table.Column<int>(type: "integer", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    reference = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    recorded_by = table.Column<Guid>(type: "uuid", nullable: false),
                    occurred_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_fee_settlements", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "payment_connections",
                schema: "ticketing",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    provider = table.Column<int>(type: "integer", nullable: false),
                    mode = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    display_label = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    supported_currencies = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    publishable_key = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    key_hint = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    encrypted_credentials = table.Column<string>(type: "text", nullable: false),
                    previous_webhook_secret_encrypted = table.Column<string>(type: "text", nullable: true),
                    previous_webhook_secret_expires_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    merchant_fingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    key_version = table.Column<int>(type: "integer", nullable: false),
                    last_verified_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_error = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    cooldown_until_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payment_connections", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "seller_fee_accounts",
                schema: "ticketing",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    billing_mode = table.Column<int>(type: "integer", nullable: false),
                    credit_balance = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    unpaid_fee_balance = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    grace_period_ends_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    billing_blocked = table.Column<bool>(type: "boolean", nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_seller_fee_accounts", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_payments_payment_connection_id",
                schema: "ticketing",
                table: "payments",
                column: "payment_connection_id");

            migrationBuilder.CreateIndex(
                name: "ix_fee_settlements_organization_id_occurred_at_utc",
                schema: "ticketing",
                table: "fee_settlements",
                columns: new[] { "organization_id", "occurred_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_payment_connections_organization_id_status",
                schema: "ticketing",
                table: "payment_connections",
                columns: new[] { "organization_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_seller_fee_accounts_organization_id_currency",
                schema: "ticketing",
                table: "seller_fee_accounts",
                columns: new[] { "organization_id", "currency" },
                unique: true);

            // Fee settlements are append-only accounting evidence: never modify or delete.
            migrationBuilder.Sql("""
                CREATE OR REPLACE FUNCTION ticketing.reject_fee_settlement_change() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION 'fee_settlements is append-only (% refused)', TG_OP;
                END;
                $$;

                CREATE TRIGGER fee_settlements_append_only
                BEFORE UPDATE OR DELETE ON ticketing.fee_settlements
                FOR EACH ROW EXECUTE FUNCTION ticketing.reject_fee_settlement_change();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS fee_settlements_append_only ON ticketing.fee_settlements; DROP FUNCTION IF EXISTS ticketing.reject_fee_settlement_change();");

            migrationBuilder.DropTable(
                name: "fee_settlements",
                schema: "ticketing");

            migrationBuilder.DropTable(
                name: "payment_connections",
                schema: "ticketing");

            migrationBuilder.DropTable(
                name: "seller_fee_accounts",
                schema: "ticketing");

            migrationBuilder.DropIndex(
                name: "ix_payments_payment_connection_id",
                schema: "ticketing",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "checkout_url",
                schema: "ticketing",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "payment_connection_id",
                schema: "ticketing",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "qr_code_data",
                schema: "ticketing",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "takedown_notice",
                schema: "ticketing",
                table: "events");

            migrationBuilder.DropColumn(
                name: "taken_down",
                schema: "ticketing",
                table: "events");
        }
}
