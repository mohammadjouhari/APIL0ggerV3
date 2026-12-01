using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IDoc.Identity.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261201100446_AddMembershipAndMembershipRoles : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "fk_membership_roles_roles_role_id",
            schema: "identity",
            table: "membership_roles");

        migrationBuilder.DropForeignKey(
            name: "fk_memberships_organizations_organization_id",
            schema: "identity",
            table: "memberships");

        migrationBuilder.DropForeignKey(
            name: "fk_memberships_users_user_id",
            schema: "identity",
            table: "memberships");

        migrationBuilder.DropIndex(
            name: "ix_memberships_organization_id",
            schema: "identity",
            table: "memberships");

        migrationBuilder.DropIndex(
            name: "ix_memberships_user_id_organization_id",
            schema: "identity",
            table: "memberships");

        migrationBuilder.DropCheckConstraint(
            name: "ck_memberships_period",
            schema: "identity",
            table: "memberships");

        migrationBuilder.DropCheckConstraint(
            name: "ck_memberships_status",
            schema: "identity",
            table: "memberships");

        migrationBuilder.DropIndex(
            name: "ix_membership_roles_role_id",
            schema: "identity",
            table: "membership_roles");

        migrationBuilder.CreateIndex(
            name: "ix_memberships_organization_id_user_id",
            schema: "identity",
            table: "memberships",
            columns: new[] { "organization_id", "user_id" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_memberships_organization_id_user_id",
            schema: "identity",
            table: "memberships");

        migrationBuilder.CreateIndex(
            name: "ix_memberships_organization_id",
            schema: "identity",
            table: "memberships",
            column: "organization_id");

        migrationBuilder.CreateIndex(
            name: "ix_memberships_user_id_organization_id",
            schema: "identity",
            table: "memberships",
            columns: new[] { "user_id", "organization_id" },
            unique: true);

        migrationBuilder.AddCheckConstraint(
            name: "ck_memberships_period",
            schema: "identity",
            table: "memberships",
            sql: "ended_on IS NULL OR started_on IS NULL OR ended_on >= started_on");

        migrationBuilder.AddCheckConstraint(
            name: "ck_memberships_status",
            schema: "identity",
            table: "memberships",
            sql: "status IN ('invited', 'active', 'suspended', 'ended')");

        migrationBuilder.CreateIndex(
            name: "ix_membership_roles_role_id",
            schema: "identity",
            table: "membership_roles",
            column: "role_id");

        migrationBuilder.AddForeignKey(
            name: "fk_membership_roles_roles_role_id",
            schema: "identity",
            table: "membership_roles",
            column: "role_id",
            principalSchema: "identity",
            principalTable: "roles",
            principalColumn: "id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "fk_memberships_organizations_organization_id",
            schema: "identity",
            table: "memberships",
            column: "organization_id",
            principalSchema: "identity",
            principalTable: "organizations",
            principalColumn: "id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "fk_memberships_users_user_id",
            schema: "identity",
            table: "memberships",
            column: "user_id",
            principalSchema: "identity",
            principalTable: "users",
            principalColumn: "id",
            onDelete: ReferentialAction.Restrict);
    }
}
