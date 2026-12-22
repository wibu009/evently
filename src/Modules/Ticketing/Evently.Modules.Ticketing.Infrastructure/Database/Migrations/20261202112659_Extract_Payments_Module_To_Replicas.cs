using System;
using Microsoft.EntityFrameworkCore.Migrations;

#pragma warning disable CA1861, IDE0161
#nullable disable

namespace Evently.Modules.Ticketing.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class Extract_Payments_Module_To_Replicas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_payment_connections_external_account_id",
                schema: "ticketing",
                table: "payment_connections");

            migrationBuilder.DropColumn(
                name: "cooldown_until_utc",
                schema: "ticketing",
                table: "payment_connections");

            migrationBuilder.DropColumn(
                name: "created_at_utc",
                schema: "ticketing",
                table: "payment_connections");

            migrationBuilder.DropColumn(
                name: "display_label",
                schema: "ticketing",
                table: "payment_connections");

            migrationBuilder.DropColumn(
                name: "encrypted_credentials",
                schema: "ticketing",
                table: "payment_connections");

            migrationBuilder.DropColumn(
                name: "external_account_id",
                schema: "ticketing",
                table: "payment_connections");

            migrationBuilder.DropColumn(
                name: "key_hint",
                schema: "ticketing",
                table: "payment_connections");

            migrationBuilder.DropColumn(
                name: "key_version",
                schema: "ticketing",
                table: "payment_connections");

            migrationBuilder.DropColumn(
                name: "last_error",
                schema: "ticketing",
                table: "payment_connections");

            migrationBuilder.DropColumn(
                name: "last_verified_at_utc",
                schema: "ticketing",
                table: "payment_connections");

            migrationBuilder.DropColumn(
                name: "merchant_fingerprint",
                schema: "ticketing",
                table: "payment_connections");

            migrationBuilder.DropColumn(
                name: "payout_destination",
                schema: "ticketing",
                table: "payment_connections");

            migrationBuilder.DropColumn(
                name: "previous_webhook_secret_encrypted",
                schema: "ticketing",
                table: "payment_connections");

            migrationBuilder.DropColumn(
                name: "previous_webhook_secret_expires_at_utc",
                schema: "ticketing",
                table: "payment_connections");

            migrationBuilder.DropColumn(
                name: "publishable_key",
                schema: "ticketing",
                table: "payment_connections");

            migrationBuilder.RenameColumn(
                name: "webhook_auto_registered",
                schema: "ticketing",
                table: "payment_connections",
                newName: "splits_platform_fee");

            migrationBuilder.RenameColumn(
                name: "updated_at_utc",
                schema: "ticketing",
                table: "payment_connections",
                newName: "changed_at_utc");

            migrationBuilder.AlterColumn<string>(
                name: "provider",
                schema: "ticketing",
                table: "payment_connections",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "splits_platform_fee",
                schema: "ticketing",
                table: "payment_connections",
                newName: "webhook_auto_registered");

            migrationBuilder.RenameColumn(
                name: "changed_at_utc",
                schema: "ticketing",
                table: "payment_connections",
                newName: "updated_at_utc");

            migrationBuilder.AlterColumn<int>(
                name: "provider",
                schema: "ticketing",
                table: "payment_connections",
                type: "integer",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20);

            migrationBuilder.AddColumn<DateTime>(
                name: "cooldown_until_utc",
                schema: "ticketing",
                table: "payment_connections",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "created_at_utc",
                schema: "ticketing",
                table: "payment_connections",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "display_label",
                schema: "ticketing",
                table: "payment_connections",
                type: "character varying(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "encrypted_credentials",
                schema: "ticketing",
                table: "payment_connections",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "external_account_id",
                schema: "ticketing",
                table: "payment_connections",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "key_hint",
                schema: "ticketing",
                table: "payment_connections",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "key_version",
                schema: "ticketing",
                table: "payment_connections",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "last_error",
                schema: "ticketing",
                table: "payment_connections",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "last_verified_at_utc",
                schema: "ticketing",
                table: "payment_connections",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "merchant_fingerprint",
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

            migrationBuilder.AddColumn<string>(
                name: "previous_webhook_secret_encrypted",
                schema: "ticketing",
                table: "payment_connections",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "previous_webhook_secret_expires_at_utc",
                schema: "ticketing",
                table: "payment_connections",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "publishable_key",
                schema: "ticketing",
                table: "payment_connections",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_payment_connections_external_account_id",
                schema: "ticketing",
                table: "payment_connections",
                column: "external_account_id",
                filter: "external_account_id IS NOT NULL");
        }
    }
}
