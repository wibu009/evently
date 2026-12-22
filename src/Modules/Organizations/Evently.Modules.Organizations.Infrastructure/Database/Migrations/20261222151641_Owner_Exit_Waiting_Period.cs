using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Evently.Modules.Organizations.Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class Owner_Exit_Waiting_Period : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "owner_exit_at_utc",
            schema: "organizations",
            table: "organization_members",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "owner_exit_requested_by",
            schema: "organizations",
            table: "organization_members",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "owner_exit_role",
            schema: "organizations",
            table: "organization_members",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "owner_since_utc",
            schema: "organizations",
            table: "organization_members",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "ix_organization_members_owner_exit_at_utc",
            schema: "organizations",
            table: "organization_members",
            column: "owner_exit_at_utc",
            filter: "owner_exit_at_utc IS NOT NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_organization_members_owner_exit_at_utc",
            schema: "organizations",
            table: "organization_members");

        migrationBuilder.DropColumn(
            name: "owner_exit_at_utc",
            schema: "organizations",
            table: "organization_members");

        migrationBuilder.DropColumn(
            name: "owner_exit_requested_by",
            schema: "organizations",
            table: "organization_members");

        migrationBuilder.DropColumn(
            name: "owner_exit_role",
            schema: "organizations",
            table: "organization_members");

        migrationBuilder.DropColumn(
            name: "owner_since_utc",
            schema: "organizations",
            table: "organization_members");
    }
}
