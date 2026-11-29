using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1861 // Prefer 'static readonly' fields over constant array arguments

namespace Evently.Modules.Ticketing.Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class Order_Fulfillment_Saga_And_Customer_Payments : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "canceled_at_utc",
            schema: "ticketing",
            table: "payments",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "failed_attempts",
            schema: "ticketing",
            table: "payments",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<string>(
            name: "last_failed_attempt_reference",
            schema: "ticketing",
            table: "payments",
            type: "character varying(200)",
            maxLength: 200,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "provider",
            schema: "ticketing",
            table: "payments",
            type: "character varying(20)",
            maxLength: 20,
            nullable: false,
            defaultValue: "fake");

        migrationBuilder.AddColumn<int>(
            name: "attempts",
            schema: "ticketing",
            table: "outbox_messages",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<DateTime>(
            name: "next_attempt_on_utc",
            schema: "ticketing",
            table: "outbox_messages",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "attempts",
            schema: "ticketing",
            table: "inbox_messages",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<DateTime>(
            name: "next_attempt_on_utc",
            schema: "ticketing",
            table: "inbox_messages",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "order_fulfillments",
            schema: "ticketing",
            columns: table => new
            {
                correlation_id = table.Column<Guid>(type: "uuid", nullable: false),
                current_state = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                placed_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                payment_due_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                payment_attempts = table.Column<int>(type: "integer", nullable: false),
                last_payment_failure = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                paid_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                fulfilled_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                closed_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                cancellation_reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                // Optimistic concurrency uses PostgreSQL's built-in xmin system column — no column to create.
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_order_fulfillments", x => x.correlation_id);
            });

        migrationBuilder.CreateIndex(
            name: "ix_outbox_messages_processed_on_utc_next_attempt_on_utc",
            schema: "ticketing",
            table: "outbox_messages",
            columns: new[] { "processed_on_utc", "next_attempt_on_utc" });

        migrationBuilder.CreateIndex(
            name: "ix_inbox_messages_processed_on_utc_next_attempt_on_utc",
            schema: "ticketing",
            table: "inbox_messages",
            columns: new[] { "processed_on_utc", "next_attempt_on_utc" });

        migrationBuilder.CreateIndex(
            name: "ix_order_fulfillments_current_state",
            schema: "ticketing",
            table: "order_fulfillments",
            column: "current_state");

        migrationBuilder.CreateIndex(
            name: "ix_order_fulfillments_customer_id",
            schema: "ticketing",
            table: "order_fulfillments",
            column: "customer_id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "order_fulfillments",
            schema: "ticketing");

        migrationBuilder.DropIndex(
            name: "ix_outbox_messages_processed_on_utc_next_attempt_on_utc",
            schema: "ticketing",
            table: "outbox_messages");

        migrationBuilder.DropIndex(
            name: "ix_inbox_messages_processed_on_utc_next_attempt_on_utc",
            schema: "ticketing",
            table: "inbox_messages");

        migrationBuilder.DropColumn(
            name: "canceled_at_utc",
            schema: "ticketing",
            table: "payments");

        migrationBuilder.DropColumn(
            name: "failed_attempts",
            schema: "ticketing",
            table: "payments");

        migrationBuilder.DropColumn(
            name: "last_failed_attempt_reference",
            schema: "ticketing",
            table: "payments");

        migrationBuilder.DropColumn(
            name: "provider",
            schema: "ticketing",
            table: "payments");

        migrationBuilder.DropColumn(
            name: "attempts",
            schema: "ticketing",
            table: "outbox_messages");

        migrationBuilder.DropColumn(
            name: "next_attempt_on_utc",
            schema: "ticketing",
            table: "outbox_messages");

        migrationBuilder.DropColumn(
            name: "attempts",
            schema: "ticketing",
            table: "inbox_messages");

        migrationBuilder.DropColumn(
            name: "next_attempt_on_utc",
            schema: "ticketing",
            table: "inbox_messages");
    }
}
