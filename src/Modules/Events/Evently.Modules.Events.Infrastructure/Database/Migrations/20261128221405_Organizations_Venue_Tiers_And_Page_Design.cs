using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1861 // Prefer 'static readonly' fields over constant array arguments

namespace Evently.Modules.Events.Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class Organizations_Venue_Tiers_And_Page_Design : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<decimal>(
            name: "compare_at_price",
            schema: "events",
            table: "ticket_types",
            type: "numeric",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "description",
            schema: "events",
            table: "ticket_types",
            type: "character varying(500)",
            maxLength: 500,
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "max_per_order",
            schema: "events",
            table: "ticket_types",
            type: "integer",
            nullable: false,
            defaultValue: 10);

        migrationBuilder.AddColumn<string>(
            name: "perks",
            schema: "events",
            table: "ticket_types",
            type: "jsonb",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "zone",
            schema: "events",
            table: "ticket_types",
            type: "character varying(60)",
            maxLength: 60,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "background_color",
            schema: "events",
            table: "events",
            type: "character varying(7)",
            maxLength: 7,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "foreground_color",
            schema: "events",
            table: "events",
            type: "character varying(7)",
            maxLength: 7,
            nullable: true);

        migrationBuilder.AddColumn<double>(
            name: "latitude",
            schema: "events",
            table: "events",
            type: "double precision",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "layout",
            schema: "events",
            table: "events",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<double>(
            name: "longitude",
            schema: "events",
            table: "events",
            type: "double precision",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "organization_id",
            schema: "events",
            table: "events",
            type: "uuid",
            nullable: false,
            defaultValue: Guid.Empty);

        migrationBuilder.AddColumn<DateTime>(
            name: "published_at_utc",
            schema: "events",
            table: "events",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "tagline",
            schema: "events",
            table: "events",
            type: "character varying(140)",
            maxLength: 140,
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "texture",
            schema: "events",
            table: "events",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<int>(
            name: "typeface",
            schema: "events",
            table: "events",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<string>(
            name: "venue_map_url",
            schema: "events",
            table: "events",
            type: "character varying(500)",
            maxLength: 500,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "venue_name",
            schema: "events",
            table: "events",
            type: "character varying(120)",
            maxLength: 120,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "caption",
            schema: "events",
            table: "event_images",
            type: "character varying(140)",
            maxLength: 140,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "external_id",
            schema: "events",
            table: "event_images",
            type: "character varying(32)",
            maxLength: 32,
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "kind",
            schema: "events",
            table: "event_images",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.CreateTable(
            name: "organizations",
            schema: "events",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                slug = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                status = table.Column<int>(type: "integer", nullable: false),
                created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_organizations", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "organization_members",
            schema: "events",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: true),
                email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false),
                role = table.Column<int>(type: "integer", nullable: false),
                invited_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                joined_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_organization_members", x => x.id);
                table.ForeignKey(
                    name: "fk_organization_members_organizations_organization_id",
                    column: x => x.organization_id,
                    principalSchema: "events",
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_events_organization_id_start_at_utc",
            schema: "events",
            table: "events",
            columns: new[] { "organization_id", "start_at_utc" });

        migrationBuilder.CreateIndex(
            name: "ix_events_status_published_at_utc",
            schema: "events",
            table: "events",
            columns: new[] { "status", "published_at_utc" });

        migrationBuilder.CreateIndex(
            name: "ix_events_status_start_at_utc_id",
            schema: "events",
            table: "events",
            columns: new[] { "status", "start_at_utc", "id" });

        migrationBuilder.CreateIndex(
            name: "ix_organization_members_email",
            schema: "events",
            table: "organization_members",
            column: "email");

        migrationBuilder.CreateIndex(
            name: "ix_organization_members_organization_id_email",
            schema: "events",
            table: "organization_members",
            columns: new[] { "organization_id", "email" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_organization_members_organization_id_user_id",
            schema: "events",
            table: "organization_members",
            columns: new[] { "organization_id", "user_id" },
            unique: true,
            filter: "user_id IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "ix_organization_members_user_id",
            schema: "events",
            table: "organization_members",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "ix_organizations_slug",
            schema: "events",
            table: "organizations",
            column: "slug",
            unique: true);

        migrationBuilder.AddForeignKey(
            name: "fk_events_organizations_organization_id",
            schema: "events",
            table: "events",
            column: "organization_id",
            principalSchema: "events",
            principalTable: "organizations",
            principalColumn: "id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "fk_events_organizations_organization_id",
            schema: "events",
            table: "events");

        migrationBuilder.DropTable(
            name: "organization_members",
            schema: "events");

        migrationBuilder.DropTable(
            name: "organizations",
            schema: "events");

        migrationBuilder.DropIndex(
            name: "ix_events_organization_id_start_at_utc",
            schema: "events",
            table: "events");

        migrationBuilder.DropIndex(
            name: "ix_events_status_published_at_utc",
            schema: "events",
            table: "events");

        migrationBuilder.DropIndex(
            name: "ix_events_status_start_at_utc_id",
            schema: "events",
            table: "events");

        migrationBuilder.DropColumn(
            name: "compare_at_price",
            schema: "events",
            table: "ticket_types");

        migrationBuilder.DropColumn(
            name: "description",
            schema: "events",
            table: "ticket_types");

        migrationBuilder.DropColumn(
            name: "max_per_order",
            schema: "events",
            table: "ticket_types");

        migrationBuilder.DropColumn(
            name: "perks",
            schema: "events",
            table: "ticket_types");

        migrationBuilder.DropColumn(
            name: "zone",
            schema: "events",
            table: "ticket_types");

        migrationBuilder.DropColumn(
            name: "background_color",
            schema: "events",
            table: "events");

        migrationBuilder.DropColumn(
            name: "foreground_color",
            schema: "events",
            table: "events");

        migrationBuilder.DropColumn(
            name: "latitude",
            schema: "events",
            table: "events");

        migrationBuilder.DropColumn(
            name: "layout",
            schema: "events",
            table: "events");

        migrationBuilder.DropColumn(
            name: "longitude",
            schema: "events",
            table: "events");

        migrationBuilder.DropColumn(
            name: "organization_id",
            schema: "events",
            table: "events");

        migrationBuilder.DropColumn(
            name: "published_at_utc",
            schema: "events",
            table: "events");

        migrationBuilder.DropColumn(
            name: "tagline",
            schema: "events",
            table: "events");

        migrationBuilder.DropColumn(
            name: "texture",
            schema: "events",
            table: "events");

        migrationBuilder.DropColumn(
            name: "typeface",
            schema: "events",
            table: "events");

        migrationBuilder.DropColumn(
            name: "venue_map_url",
            schema: "events",
            table: "events");

        migrationBuilder.DropColumn(
            name: "venue_name",
            schema: "events",
            table: "events");

        migrationBuilder.DropColumn(
            name: "caption",
            schema: "events",
            table: "event_images");

        migrationBuilder.DropColumn(
            name: "external_id",
            schema: "events",
            table: "event_images");

        migrationBuilder.DropColumn(
            name: "kind",
            schema: "events",
            table: "event_images");
    }
}
