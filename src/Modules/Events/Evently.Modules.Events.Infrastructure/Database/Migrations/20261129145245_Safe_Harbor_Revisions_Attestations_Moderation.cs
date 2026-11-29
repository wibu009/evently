using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1861 // Prefer 'static readonly' fields over constant array arguments

namespace Evently.Modules.Events.Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class Safe_Harbor_Revisions_Attestations_Moderation : Migration
{
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "flag_reason",
                schema: "events",
                table: "events",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "flagged_for_review",
                schema: "events",
                table: "events",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "legal_hold",
                schema: "events",
                table: "events",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "takedown_legal_basis_ref",
                schema: "events",
                table: "events",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "takedown_public_notice",
                schema: "events",
                table: "events",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "takedown_reason_code",
                schema: "events",
                table: "events",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "taken_down_at_utc",
                schema: "events",
                table: "events",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "taken_down_by",
                schema: "events",
                table: "events",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "blocked_identities",
                schema: "events",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<int>(type: "integer", nullable: false),
                    value_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    masked_hint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    source_organization_id = table.Column<Guid>(type: "uuid", nullable: true),
                    reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    blocked_by = table.Column<Guid>(type: "uuid", nullable: false),
                    blocked_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_blocked_identities", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "event_publish_attestations",
                schema: "events",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    event_id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    actor_id = table.Column<Guid>(type: "uuid", nullable: false),
                    attestation_version = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    attestation_text_sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    permit_reference = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    client_ip = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    user_agent = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                    attested_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_event_publish_attestations", x => x.id);
                    table.ForeignKey(
                        name: "fk_event_publish_attestations_events_event_id",
                        column: x => x.event_id,
                        principalSchema: "events",
                        principalTable: "events",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_event_publish_attestations_organizations_organization_id",
                        column: x => x.organization_id,
                        principalSchema: "events",
                        principalTable: "organizations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "event_revisions",
                schema: "events",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    event_id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    revision_number = table.Column<int>(type: "integer", nullable: false),
                    action = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    actor_id = table.Column<Guid>(type: "uuid", nullable: false),
                    client_ip = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    occurred_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    snapshot_json = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_event_revisions", x => x.id);
                    table.ForeignKey(
                        name: "fk_event_revisions_events_event_id",
                        column: x => x.event_id,
                        principalSchema: "events",
                        principalTable: "events",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "moderation_reports",
                schema: "events",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    event_id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reporter_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    reporter_email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    category = table.Column<int>(type: "integer", nullable: false),
                    details = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    evidence_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    reference_number = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    reported_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    reviewed_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    reviewed_by = table.Column<Guid>(type: "uuid", nullable: true),
                    resolution_note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_moderation_reports", x => x.id);
                    table.ForeignKey(
                        name: "fk_moderation_reports_events_event_id",
                        column: x => x.event_id,
                        principalSchema: "events",
                        principalTable: "events",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_moderation_reports_organizations_organization_id",
                        column: x => x.organization_id,
                        principalSchema: "events",
                        principalTable: "organizations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_events_flagged_for_review",
                schema: "events",
                table: "events",
                column: "flagged_for_review");

            migrationBuilder.CreateIndex(
                name: "ix_blocked_identities_kind_value_hash_is_active",
                schema: "events",
                table: "blocked_identities",
                columns: new[] { "kind", "value_hash", "is_active" });

            migrationBuilder.CreateIndex(
                name: "ix_event_publish_attestations_event_id_attested_at_utc",
                schema: "events",
                table: "event_publish_attestations",
                columns: new[] { "event_id", "attested_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_event_publish_attestations_organization_id",
                schema: "events",
                table: "event_publish_attestations",
                column: "organization_id");

            migrationBuilder.CreateIndex(
                name: "ix_event_revisions_event_id_revision_number",
                schema: "events",
                table: "event_revisions",
                columns: new[] { "event_id", "revision_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_moderation_reports_event_id",
                schema: "events",
                table: "moderation_reports",
                column: "event_id");

            migrationBuilder.CreateIndex(
                name: "ix_moderation_reports_organization_id",
                schema: "events",
                table: "moderation_reports",
                column: "organization_id");

            migrationBuilder.CreateIndex(
                name: "ix_moderation_reports_reference_number",
                schema: "events",
                table: "moderation_reports",
                column: "reference_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_moderation_reports_status_reported_at_utc",
                schema: "events",
                table: "moderation_reports",
                columns: new[] { "status", "reported_at_utc" });

            // Revisions and publish attestations are legal compliance evidence: append-only at the DB layer.
            migrationBuilder.Sql("""
                CREATE OR REPLACE FUNCTION events.reject_safe_harbor_evidence_change() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION '% is append-only (% refused)', TG_TABLE_NAME, TG_OP;
                END;
                $$;

                CREATE TRIGGER event_revisions_append_only
                BEFORE UPDATE OR DELETE ON events.event_revisions
                FOR EACH ROW EXECUTE FUNCTION events.reject_safe_harbor_evidence_change();

                CREATE TRIGGER event_publish_attestations_append_only
                BEFORE UPDATE OR DELETE ON events.event_publish_attestations
                FOR EACH ROW EXECUTE FUNCTION events.reject_safe_harbor_evidence_change();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS event_revisions_append_only ON events.event_revisions;
                DROP TRIGGER IF EXISTS event_publish_attestations_append_only ON events.event_publish_attestations;
                DROP FUNCTION IF EXISTS events.reject_safe_harbor_evidence_change();
                """);

            migrationBuilder.DropTable(
                name: "blocked_identities",
                schema: "events");

            migrationBuilder.DropTable(
                name: "event_publish_attestations",
                schema: "events");

            migrationBuilder.DropTable(
                name: "event_revisions",
                schema: "events");

            migrationBuilder.DropTable(
                name: "moderation_reports",
                schema: "events");

            migrationBuilder.DropIndex(
                name: "ix_events_flagged_for_review",
                schema: "events",
                table: "events");

            migrationBuilder.DropColumn(
                name: "flag_reason",
                schema: "events",
                table: "events");

            migrationBuilder.DropColumn(
                name: "flagged_for_review",
                schema: "events",
                table: "events");

            migrationBuilder.DropColumn(
                name: "legal_hold",
                schema: "events",
                table: "events");

            migrationBuilder.DropColumn(
                name: "takedown_legal_basis_ref",
                schema: "events",
                table: "events");

            migrationBuilder.DropColumn(
                name: "takedown_public_notice",
                schema: "events",
                table: "events");

            migrationBuilder.DropColumn(
                name: "takedown_reason_code",
                schema: "events",
                table: "events");

            migrationBuilder.DropColumn(
                name: "taken_down_at_utc",
                schema: "events",
                table: "events");

            migrationBuilder.DropColumn(
                name: "taken_down_by",
                schema: "events",
                table: "events");
        }
}
