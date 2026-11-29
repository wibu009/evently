using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1861 // Prefer 'static readonly' fields over constant array arguments

namespace Evently.Modules.Attendance.Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class Outbox_Inbox_Retry_With_Backoff : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "attempts",
            schema: "attendance",
            table: "outbox_messages",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<DateTime>(
            name: "next_attempt_on_utc",
            schema: "attendance",
            table: "outbox_messages",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "attempts",
            schema: "attendance",
            table: "inbox_messages",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<DateTime>(
            name: "next_attempt_on_utc",
            schema: "attendance",
            table: "inbox_messages",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "ix_outbox_messages_processed_on_utc_next_attempt_on_utc",
            schema: "attendance",
            table: "outbox_messages",
            columns: new[] { "processed_on_utc", "next_attempt_on_utc" });

        migrationBuilder.CreateIndex(
            name: "ix_inbox_messages_processed_on_utc_next_attempt_on_utc",
            schema: "attendance",
            table: "inbox_messages",
            columns: new[] { "processed_on_utc", "next_attempt_on_utc" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_outbox_messages_processed_on_utc_next_attempt_on_utc",
            schema: "attendance",
            table: "outbox_messages");

        migrationBuilder.DropIndex(
            name: "ix_inbox_messages_processed_on_utc_next_attempt_on_utc",
            schema: "attendance",
            table: "inbox_messages");

        migrationBuilder.DropColumn(
            name: "attempts",
            schema: "attendance",
            table: "outbox_messages");

        migrationBuilder.DropColumn(
            name: "next_attempt_on_utc",
            schema: "attendance",
            table: "outbox_messages");

        migrationBuilder.DropColumn(
            name: "attempts",
            schema: "attendance",
            table: "inbox_messages");

        migrationBuilder.DropColumn(
            name: "next_attempt_on_utc",
            schema: "attendance",
            table: "inbox_messages");
    }
}
