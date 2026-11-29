using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1861 // Prefer 'static readonly' fields over constant array arguments

namespace Evently.Modules.Ticketing.Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class Organizations_Tenant_Scope : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_promo_codes_code",
            schema: "ticketing",
            table: "promo_codes");

        migrationBuilder.AddColumn<Guid>(
            name: "organization_id",
            schema: "ticketing",
            table: "promo_codes",
            type: "uuid",
            nullable: false,
            defaultValue: Guid.Empty);

        migrationBuilder.AddColumn<Guid>(
            name: "organization_id",
            schema: "ticketing",
            table: "orders",
            type: "uuid",
            nullable: false,
            defaultValue: Guid.Empty);

        migrationBuilder.AddColumn<Guid>(
            name: "organization_id",
            schema: "ticketing",
            table: "events",
            type: "uuid",
            nullable: false,
            defaultValue: Guid.Empty);

        migrationBuilder.CreateTable(
            name: "organization_members",
            schema: "ticketing",
            columns: table => new
            {
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                role = table.Column<int>(type: "integer", nullable: false),
                is_member = table.Column<bool>(type: "boolean", nullable: false),
                changed_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_organization_members", x => new { x.user_id, x.organization_id });
            });

        migrationBuilder.CreateIndex(
            name: "ix_promo_codes_organization_id_code",
            schema: "ticketing",
            table: "promo_codes",
            columns: new[] { "organization_id", "code" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_orders_organization_id_created_at_utc",
            schema: "ticketing",
            table: "orders",
            columns: new[] { "organization_id", "created_at_utc" });

        migrationBuilder.CreateIndex(
            name: "ix_events_organization_id",
            schema: "ticketing",
            table: "events",
            column: "organization_id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "organization_members",
            schema: "ticketing");

        migrationBuilder.DropIndex(
            name: "ix_promo_codes_organization_id_code",
            schema: "ticketing",
            table: "promo_codes");

        migrationBuilder.DropIndex(
            name: "ix_orders_organization_id_created_at_utc",
            schema: "ticketing",
            table: "orders");

        migrationBuilder.DropIndex(
            name: "ix_events_organization_id",
            schema: "ticketing",
            table: "events");

        migrationBuilder.DropColumn(
            name: "organization_id",
            schema: "ticketing",
            table: "promo_codes");

        migrationBuilder.DropColumn(
            name: "organization_id",
            schema: "ticketing",
            table: "orders");

        migrationBuilder.DropColumn(
            name: "organization_id",
            schema: "ticketing",
            table: "events");

        migrationBuilder.CreateIndex(
            name: "ix_promo_codes_code",
            schema: "ticketing",
            table: "promo_codes",
            column: "code",
            unique: true);
    }
}
