using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Evently.Modules.Events.Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class Adaptive_Themes_And_Organization_Landing_Design : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "accent_color",
                schema: "events",
                table: "organizations",
                type: "character varying(7)",
                maxLength: 7,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "background_color",
                schema: "events",
                table: "organizations",
                type: "character varying(7)",
                maxLength: 7,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "corner_style",
                schema: "events",
                table: "organizations",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "dark_accent_color",
                schema: "events",
                table: "organizations",
                type: "character varying(7)",
                maxLength: 7,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "dark_background_color",
                schema: "events",
                table: "organizations",
                type: "character varying(7)",
                maxLength: 7,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "dark_foreground_color",
                schema: "events",
                table: "organizations",
                type: "character varying(7)",
                maxLength: 7,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "event_list_style",
                schema: "events",
                table: "organizations",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "foreground_color",
                schema: "events",
                table: "organizations",
                type: "character varying(7)",
                maxLength: 7,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "headline_style",
                schema: "events",
                table: "organizations",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "hero_banner_url",
                schema: "events",
                table: "organizations",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "layout",
                schema: "events",
                table: "organizations",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "location",
                schema: "events",
                table: "organizations",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "logo_url",
                schema: "events",
                table: "organizations",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ornament_style",
                schema: "events",
                table: "organizations",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "surface_style",
                schema: "events",
                table: "organizations",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "tagline",
                schema: "events",
                table: "organizations",
                type: "character varying(140)",
                maxLength: 140,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "texture",
                schema: "events",
                table: "organizations",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "typeface",
                schema: "events",
                table: "organizations",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "website_url",
                schema: "events",
                table: "organizations",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "corner_style",
                schema: "events",
                table: "events",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "dark_accent_color",
                schema: "events",
                table: "events",
                type: "character varying(7)",
                maxLength: 7,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "dark_background_color",
                schema: "events",
                table: "events",
                type: "character varying(7)",
                maxLength: 7,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "dark_foreground_color",
                schema: "events",
                table: "events",
                type: "character varying(7)",
                maxLength: 7,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "headline_style",
                schema: "events",
                table: "events",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ornament_style",
                schema: "events",
                table: "events",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "surface_style",
                schema: "events",
                table: "events",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "accent_color",
                schema: "events",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "background_color",
                schema: "events",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "corner_style",
                schema: "events",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "dark_accent_color",
                schema: "events",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "dark_background_color",
                schema: "events",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "dark_foreground_color",
                schema: "events",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "event_list_style",
                schema: "events",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "foreground_color",
                schema: "events",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "headline_style",
                schema: "events",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "hero_banner_url",
                schema: "events",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "layout",
                schema: "events",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "location",
                schema: "events",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "logo_url",
                schema: "events",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "ornament_style",
                schema: "events",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "surface_style",
                schema: "events",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "tagline",
                schema: "events",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "texture",
                schema: "events",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "typeface",
                schema: "events",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "website_url",
                schema: "events",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "corner_style",
                schema: "events",
                table: "events");

            migrationBuilder.DropColumn(
                name: "dark_accent_color",
                schema: "events",
                table: "events");

            migrationBuilder.DropColumn(
                name: "dark_background_color",
                schema: "events",
                table: "events");

            migrationBuilder.DropColumn(
                name: "dark_foreground_color",
                schema: "events",
                table: "events");

            migrationBuilder.DropColumn(
                name: "headline_style",
                schema: "events",
                table: "events");

            migrationBuilder.DropColumn(
                name: "ornament_style",
                schema: "events",
                table: "events");

            migrationBuilder.DropColumn(
                name: "surface_style",
                schema: "events",
                table: "events");
        }
    }
