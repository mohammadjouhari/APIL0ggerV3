using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IDoc.Identity.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261126151741_FixSecurityEventTypeConstraint : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "ck_security_events_type",
            schema: "identity",
            table: "security_events");

        migrationBuilder.Sql("""
        ALTER TABLE "identity"."security_events"
        ALTER COLUMN "type" TYPE integer
        USING CASE
            WHEN "type" ~ '^[0-9]+$' THEN "type"::integer
            WHEN "type" = 'login_succeeded' THEN 0
            WHEN "type" = 'login_failed' THEN 1
            WHEN "type" = 'logout' THEN 2
            WHEN "type" = 'account_locked' THEN 3
            WHEN "type" = 'password_changed' THEN 4
            WHEN "type" = 'password_reset_requested' THEN 5
            WHEN "type" = 'contact_verified' THEN 6
            WHEN "type" = 'mfa_enabled' THEN 7
            WHEN "type" = 'mfa_disabled' THEN 8
            WHEN "type" = 'session_revoked' THEN 9
            WHEN "type" = 'refresh_token_reused' THEN 10
            WHEN "type" = 'token_refresh_failed' THEN 11
            WHEN "type" = 'refresh_token_null' THEN 12
            WHEN "type" = 'token_refreshed' THEN 13
            WHEN "type" = 'role_granted' THEN 14
            WHEN "type" = 'role_revoked' THEN 15
            WHEN "type" = 'impersonation_started' THEN 16
            WHEN "type" = 'impersonation_ended' THEN 17
            ELSE 0
        END;
        """);

        migrationBuilder.AddCheckConstraint(
            name: "ck_security_events_type",
            schema: "identity",
            table: "security_events",
            sql: "type BETWEEN 0 AND 17");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "ck_security_events_type",
            schema: "identity",
            table: "security_events");

        migrationBuilder.AlterColumn<string>(
            name: "type",
            schema: "identity",
            table: "security_events",
            type: "text",
            nullable: false,
            oldClrType: typeof(int),
            oldType: "integer");

        migrationBuilder.AddCheckConstraint(
            name: "ck_security_events_type",
            schema: "identity",
            table: "security_events",
            sql: "type IN ('login_succeeded', 'login_failed', 'logout', 'account_locked', 'password_changed', 'password_reset_requested', 'contact_verified', 'mfa_enabled', 'mfa_disabled', 'session_revoked', 'refresh_token_reused', 'role_granted', 'role_revoked', 'impersonation_started', 'impersonation_ended')");
    }
}
