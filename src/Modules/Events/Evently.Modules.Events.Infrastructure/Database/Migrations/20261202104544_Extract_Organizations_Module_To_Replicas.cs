using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1861 // Prefer 'static readonly' fields over constant array arguments

namespace Evently.Modules.Events.Infrastructure.Database.Migrations;

    /// <inheritdoc />
    public partial class Extract_Organizations_Module_To_Replicas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_event_publish_attestations_organizations_organization_id",
                schema: "events",
                table: "event_publish_attestations");

            migrationBuilder.DropForeignKey(
                name: "fk_events_organizations_organization_id",
                schema: "events",
                table: "events");

            migrationBuilder.DropForeignKey(
                name: "fk_moderation_reports_organizations_organization_id",
                schema: "events",
                table: "moderation_reports");

            migrationBuilder.DropForeignKey(
                name: "fk_organization_members_organizations_organization_id",
                schema: "events",
                table: "organization_members");

            migrationBuilder.DropForeignKey(
                name: "fk_organization_seller_agreements_organizations_organization_id",
                schema: "events",
                table: "organization_seller_agreements");

            migrationBuilder.DropTable(
                name: "blocked_identities",
                schema: "events");

            migrationBuilder.DropPrimaryKey(
                name: "pk_organization_members",
                schema: "events",
                table: "organization_members");

            migrationBuilder.DropIndex(
                name: "ix_organization_members_email",
                schema: "events",
                table: "organization_members");

            migrationBuilder.DropIndex(
                name: "ix_organization_members_organization_id_email",
                schema: "events",
                table: "organization_members");

            migrationBuilder.DropIndex(
                name: "ix_organization_members_organization_id_user_id",
                schema: "events",
                table: "organization_members");

            migrationBuilder.DropIndex(
                name: "ix_moderation_reports_organization_id",
                schema: "events",
                table: "moderation_reports");

            migrationBuilder.DropIndex(
                name: "ix_event_publish_attestations_organization_id",
                schema: "events",
                table: "event_publish_attestations");

            migrationBuilder.DropColumn(
                name: "seller_agreement_accepted_at_utc",
                schema: "events",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "seller_agreement_accepted_by",
                schema: "events",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "seller_agreement_accepted_from_ip",
                schema: "events",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "status_changed_at_utc",
                schema: "events",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "status_reason",
                schema: "events",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "verification_request_note",
                schema: "events",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "id",
                schema: "events",
                table: "organization_members");

            migrationBuilder.DropColumn(
                name: "email",
                schema: "events",
                table: "organization_members");

            migrationBuilder.DropColumn(
                name: "joined_at_utc",
                schema: "events",
                table: "organization_members");

            migrationBuilder.RenameColumn(
                name: "created_at_utc",
                schema: "events",
                table: "organizations",
                newName: "changed_at_utc");

            migrationBuilder.RenameColumn(
                name: "invited_at_utc",
                schema: "events",
                table: "organization_members",
                newName: "changed_at_utc");

            migrationBuilder.Sql("DELETE FROM events.organization_members WHERE user_id IS NULL;");

            migrationBuilder.AlterColumn<Guid>(
                name: "user_id",
                schema: "events",
                table: "organization_members",
                type: "uuid",
                nullable: false,
                defaultValue: Guid.Empty,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_member",
                schema: "events",
                table: "organization_members",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("UPDATE events.organization_members SET is_member = TRUE;");

            migrationBuilder.AddPrimaryKey(
                name: "pk_organization_members",
                schema: "events",
                table: "organization_members",
                columns: new[] { "user_id", "organization_id" });

            migrationBuilder.CreateIndex(
                name: "ix_organization_members_organization_id",
                schema: "events",
                table: "organization_members",
                column: "organization_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "pk_organization_members",
                schema: "events",
                table: "organization_members");

            migrationBuilder.DropIndex(
                name: "ix_organization_members_organization_id",
                schema: "events",
                table: "organization_members");

            migrationBuilder.DropColumn(
                name: "is_member",
                schema: "events",
                table: "organization_members");

            migrationBuilder.RenameColumn(
                name: "changed_at_utc",
                schema: "events",
                table: "organizations",
                newName: "created_at_utc");

            migrationBuilder.RenameColumn(
                name: "changed_at_utc",
                schema: "events",
                table: "organization_members",
                newName: "invited_at_utc");

            migrationBuilder.AddColumn<DateTime>(
                name: "seller_agreement_accepted_at_utc",
                schema: "events",
                table: "organizations",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "seller_agreement_accepted_by",
                schema: "events",
                table: "organizations",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "seller_agreement_accepted_from_ip",
                schema: "events",
                table: "organizations",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "status_changed_at_utc",
                schema: "events",
                table: "organizations",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "status_reason",
                schema: "events",
                table: "organizations",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "verification_request_note",
                schema: "events",
                table: "organizations",
                type: "text",
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "user_id",
                schema: "events",
                table: "organization_members",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "id",
                schema: "events",
                table: "organization_members",
                type: "uuid",
                nullable: false,
                defaultValue: Guid.Empty);

            migrationBuilder.AddColumn<string>(
                name: "email",
                schema: "events",
                table: "organization_members",
                type: "character varying(320)",
                maxLength: 320,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "joined_at_utc",
                schema: "events",
                table: "organization_members",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "pk_organization_members",
                schema: "events",
                table: "organization_members",
                column: "id");

            migrationBuilder.CreateTable(
                name: "blocked_identities",
                schema: "events",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    blocked_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    blocked_by = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    kind = table.Column<int>(type: "integer", nullable: false),
                    masked_hint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    source_organization_id = table.Column<Guid>(type: "uuid", nullable: true),
                    value_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_blocked_identities", x => x.id);
                });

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
                name: "ix_moderation_reports_organization_id",
                schema: "events",
                table: "moderation_reports",
                column: "organization_id");

            migrationBuilder.CreateIndex(
                name: "ix_event_publish_attestations_organization_id",
                schema: "events",
                table: "event_publish_attestations",
                column: "organization_id");

            migrationBuilder.CreateIndex(
                name: "ix_blocked_identities_kind_value_hash_is_active",
                schema: "events",
                table: "blocked_identities",
                columns: new[] { "kind", "value_hash", "is_active" });

            migrationBuilder.AddForeignKey(
                name: "fk_event_publish_attestations_organizations_organization_id",
                schema: "events",
                table: "event_publish_attestations",
                column: "organization_id",
                principalSchema: "events",
                principalTable: "organizations",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_events_organizations_organization_id",
                schema: "events",
                table: "events",
                column: "organization_id",
                principalSchema: "events",
                principalTable: "organizations",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_moderation_reports_organizations_organization_id",
                schema: "events",
                table: "moderation_reports",
                column: "organization_id",
                principalSchema: "events",
                principalTable: "organizations",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_organization_members_organizations_organization_id",
                schema: "events",
                table: "organization_members",
                column: "organization_id",
                principalSchema: "events",
                principalTable: "organizations",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_organization_seller_agreements_organizations_organization_id",
                schema: "events",
                table: "organization_seller_agreements",
                column: "organization_id",
                principalSchema: "events",
                principalTable: "organizations",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }
    }
