using System;
using System.Net;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace IDoc.Identity.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261122130503_InitialIdentitySchema : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "identity");

        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:PostgresExtension:citext", ",,");

        migrationBuilder.CreateTable(
            name: "countries",
            schema: "identity",
            columns: table => new
            {
                iso_code = table.Column<string>(type: "character(2)", fixedLength: true, maxLength: 2, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_countries", x => x.iso_code);
                table.CheckConstraint("ck_countries_iso_code", "iso_code ~ '^[A-Z]{2}$'");
            });

        migrationBuilder.CreateTable(
            name: "identifier_types",
            schema: "identity",
            columns: table => new
            {
                code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_identifier_types", x => x.code);
            });

        migrationBuilder.CreateTable(
            name: "legal_documents",
            schema: "identity",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                type = table.Column<string>(type: "text", nullable: false),
                version = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                locale = table.Column<string>(type: "text", nullable: false),
                published_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                content_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_legal_documents", x => x.id);
                table.CheckConstraint("ck_legal_documents_locale", "locale IN ('ar', 'en')");
                table.CheckConstraint("ck_legal_documents_type", "type IN ('terms', 'privacy')");
            });

        migrationBuilder.CreateTable(
            name: "organization_types",
            schema: "identity",
            columns: table => new
            {
                code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_organization_types", x => x.code);
            });

        migrationBuilder.CreateTable(
            name: "outbox_messages",
            schema: "identity",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                type = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                payload = table.Column<string>(type: "jsonb", nullable: false),
                occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                processed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                attempt_count = table.Column<int>(type: "integer", nullable: false),
                last_error = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_outbox_messages", x => x.id);
                table.CheckConstraint("ck_outbox_messages_attempt_count", "attempt_count >= 0");
            });

        migrationBuilder.CreateTable(
            name: "permissions",
            schema: "identity",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                service = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_permissions", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "persons",
            schema: "identity",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                birth_date = table.Column<DateOnly>(type: "date", nullable: true),
                sex = table.Column<string>(type: "text", nullable: true),
                deceased_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_persons", x => x.id);
                table.CheckConstraint("ck_persons_sex", "sex IN ('male', 'female')");
            });

        migrationBuilder.CreateTable(
            name: "relationship_types",
            schema: "identity",
            columns: table => new
            {
                code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_relationship_types", x => x.code);
            });

        migrationBuilder.CreateTable(
            name: "security_events",
            schema: "identity",
            columns: table => new
            {
                id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                type = table.Column<string>(type: "text", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: true),
                actor_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                session_id = table.Column<Guid>(type: "uuid", nullable: true),
                ip_address = table.Column<IPAddress>(type: "inet", nullable: true),
                user_agent = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                metadata = table.Column<string>(type: "jsonb", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_security_events", x => x.id);
                table.CheckConstraint("ck_security_events_type", "type IN ('login_succeeded', 'login_failed', 'logout', 'account_locked', 'password_changed', 'password_reset_requested', 'contact_verified', 'mfa_enabled', 'mfa_disabled', 'session_revoked', 'refresh_token_reused', 'role_granted', 'role_revoked', 'impersonation_started', 'impersonation_ended')");
            });

        migrationBuilder.CreateTable(
            name: "users",
            schema: "identity",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                status = table.Column<string>(type: "text", nullable: false),
                preferred_locale = table.Column<string>(type: "text", nullable: false),
                failed_login_count = table.Column<int>(type: "integer", nullable: false),
                locked_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                last_login_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_users", x => x.id);
                table.CheckConstraint("ck_users_failed_login_count", "failed_login_count >= 0");
                table.CheckConstraint("ck_users_preferred_locale", "preferred_locale IN ('ar', 'en')");
                table.CheckConstraint("ck_users_status", "status IN ('pending', 'active', 'locked', 'disabled')");
            });

        migrationBuilder.CreateTable(
            name: "organizations",
            schema: "identity",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                type_code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                parent_id = table.Column<Guid>(type: "uuid", nullable: true),
                status = table.Column<string>(type: "text", nullable: false),
                deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_organizations", x => x.id);
                table.CheckConstraint("ck_organizations_not_own_parent", "parent_id IS NULL OR parent_id <> id");
                table.CheckConstraint("ck_organizations_status", "status IN ('pending', 'active', 'suspended')");
                table.ForeignKey(
                    name: "fk_organizations_organization_types_type_code",
                    column: x => x.type_code,
                    principalSchema: "identity",
                    principalTable: "organization_types",
                    principalColumn: "code",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_organizations_organizations_parent_id",
                    column: x => x.parent_id,
                    principalSchema: "identity",
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "roles",
            schema: "identity",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                scope = table.Column<string>(type: "text", nullable: false),
                organization_type_code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_roles", x => x.id);
                table.CheckConstraint("ck_roles_platform_has_no_organization_type", "scope <> 'platform' OR organization_type_code IS NULL");
                table.CheckConstraint("ck_roles_scope", "scope IN ('platform', 'organization')");
                table.ForeignKey(
                    name: "fk_roles_organization_types_organization_type_code",
                    column: x => x.organization_type_code,
                    principalSchema: "identity",
                    principalTable: "organization_types",
                    principalColumn: "code",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "person_identifiers",
            schema: "identity",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                person_id = table.Column<Guid>(type: "uuid", nullable: false),
                identifier_type_code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                issuing_country_code = table.Column<string>(type: "character(2)", fixedLength: true, maxLength: 2, nullable: false),
                value = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                verified_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_person_identifiers", x => x.id);
                table.ForeignKey(
                    name: "fk_person_identifiers_countries_issuing_country_code",
                    column: x => x.issuing_country_code,
                    principalSchema: "identity",
                    principalTable: "countries",
                    principalColumn: "iso_code",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_person_identifiers_identifier_types_identifier_type_code",
                    column: x => x.identifier_type_code,
                    principalSchema: "identity",
                    principalTable: "identifier_types",
                    principalColumn: "code",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_person_identifiers_persons_person_id",
                    column: x => x.person_id,
                    principalSchema: "identity",
                    principalTable: "persons",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "person_names",
            schema: "identity",
            columns: table => new
            {
                person_id = table.Column<Guid>(type: "uuid", nullable: false),
                locale = table.Column<string>(type: "text", nullable: false),
                given_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                middle_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                family_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_person_names", x => new { x.person_id, x.locale });
                table.CheckConstraint("ck_person_names_locale", "locale IN ('ar', 'en')");
                table.ForeignKey(
                    name: "fk_person_names_persons_person_id",
                    column: x => x.person_id,
                    principalSchema: "identity",
                    principalTable: "persons",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "external_logins",
            schema: "identity",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                provider = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                provider_subject = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_external_logins", x => x.id);
                table.ForeignKey(
                    name: "fk_external_logins_users_user_id",
                    column: x => x.user_id,
                    principalSchema: "identity",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "mfa_factors",
            schema: "identity",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                type = table.Column<string>(type: "text", nullable: false),
                secret_encrypted = table.Column<byte[]>(type: "bytea", nullable: true),
                verified_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_mfa_factors", x => x.id);
                table.CheckConstraint("ck_mfa_factors_totp_secret", "type <> 'totp' OR secret_encrypted IS NOT NULL");
                table.CheckConstraint("ck_mfa_factors_type", "type IN ('totp', 'sms')");
                table.ForeignKey(
                    name: "fk_mfa_factors_users_user_id",
                    column: x => x.user_id,
                    principalSchema: "identity",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "password_credentials",
            schema: "identity",
            columns: table => new
            {
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                password_hash = table.Column<string>(type: "text", nullable: false),
                hash_algorithm = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                must_change = table.Column<bool>(type: "boolean", nullable: false),
                changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_password_credentials", x => x.user_id);
                table.ForeignKey(
                    name: "fk_password_credentials_users_user_id",
                    column: x => x.user_id,
                    principalSchema: "identity",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "sessions",
            schema: "identity",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                impersonator_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                client_app = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                ip_address = table.Column<IPAddress>(type: "inet", nullable: true),
                user_agent = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                last_seen_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_sessions", x => x.id);
                table.CheckConstraint("ck_sessions_not_self_impersonation", "impersonator_user_id IS NULL OR impersonator_user_id <> user_id");
                table.ForeignKey(
                    name: "fk_sessions_users_impersonator_user_id",
                    column: x => x.impersonator_user_id,
                    principalSchema: "identity",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_sessions_users_user_id",
                    column: x => x.user_id,
                    principalSchema: "identity",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "user_consents",
            schema: "identity",
            columns: table => new
            {
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                legal_document_id = table.Column<Guid>(type: "uuid", nullable: false),
                accepted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ip_address = table.Column<IPAddress>(type: "inet", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_user_consents", x => new { x.user_id, x.legal_document_id });
                table.ForeignKey(
                    name: "fk_user_consents_legal_documents_legal_document_id",
                    column: x => x.legal_document_id,
                    principalSchema: "identity",
                    principalTable: "legal_documents",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_user_consents_users_user_id",
                    column: x => x.user_id,
                    principalSchema: "identity",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "user_contacts",
            schema: "identity",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                channel = table.Column<string>(type: "text", nullable: false),
                value = table.Column<string>(type: "citext", nullable: false),
                is_primary = table.Column<bool>(type: "boolean", nullable: false),
                verified_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_user_contacts", x => x.id);
                table.CheckConstraint("ck_user_contacts_channel", "channel IN ('email', 'phone')");
                table.CheckConstraint("ck_user_contacts_value_length", "char_length(value) BETWEEN 3 AND 320");
                table.ForeignKey(
                    name: "fk_user_contacts_users_user_id",
                    column: x => x.user_id,
                    principalSchema: "identity",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "user_person_links",
            schema: "identity",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                person_id = table.Column<Guid>(type: "uuid", nullable: false),
                relationship_code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                access_level = table.Column<string>(type: "text", nullable: false),
                valid_from = table.Column<DateOnly>(type: "date", nullable: false),
                valid_to = table.Column<DateOnly>(type: "date", nullable: true),
                granted_by = table.Column<Guid>(type: "uuid", nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_user_person_links", x => x.id);
                table.CheckConstraint("ck_user_person_links_access_level", "access_level IN ('full', 'view')");
                table.CheckConstraint("ck_user_person_links_period", "valid_to IS NULL OR valid_to >= valid_from");
                table.ForeignKey(
                    name: "fk_user_person_links_persons_person_id",
                    column: x => x.person_id,
                    principalSchema: "identity",
                    principalTable: "persons",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_user_person_links_relationship_types_relationship_code",
                    column: x => x.relationship_code,
                    principalSchema: "identity",
                    principalTable: "relationship_types",
                    principalColumn: "code",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_user_person_links_users_granted_by",
                    column: x => x.granted_by,
                    principalSchema: "identity",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_user_person_links_users_user_id",
                    column: x => x.user_id,
                    principalSchema: "identity",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "memberships",
            schema: "identity",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                status = table.Column<string>(type: "text", nullable: false),
                started_on = table.Column<DateOnly>(type: "date", nullable: true),
                ended_on = table.Column<DateOnly>(type: "date", nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_memberships", x => x.id);
                table.CheckConstraint("ck_memberships_period", "ended_on IS NULL OR started_on IS NULL OR ended_on >= started_on");
                table.CheckConstraint("ck_memberships_status", "status IN ('invited', 'active', 'suspended', 'ended')");
                table.ForeignKey(
                    name: "fk_memberships_organizations_organization_id",
                    column: x => x.organization_id,
                    principalSchema: "identity",
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_memberships_users_user_id",
                    column: x => x.user_id,
                    principalSchema: "identity",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "organization_identifiers",
            schema: "identity",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                type = table.Column<string>(type: "text", nullable: false),
                value = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                expires_on = table.Column<DateOnly>(type: "date", nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_organization_identifiers", x => x.id);
                table.CheckConstraint("ck_organization_identifiers_type", "type IN ('commercial_registration', 'vat', 'moh_license')");
                table.ForeignKey(
                    name: "fk_organization_identifiers_organizations_organization_id",
                    column: x => x.organization_id,
                    principalSchema: "identity",
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "organization_names",
            schema: "identity",
            columns: table => new
            {
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                locale = table.Column<string>(type: "text", nullable: false),
                name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_organization_names", x => new { x.organization_id, x.locale });
                table.CheckConstraint("ck_organization_names_locale", "locale IN ('ar', 'en')");
                table.ForeignKey(
                    name: "fk_organization_names_organizations_organization_id",
                    column: x => x.organization_id,
                    principalSchema: "identity",
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "platform_role_assignments",
            schema: "identity",
            columns: table => new
            {
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                role_id = table.Column<Guid>(type: "uuid", nullable: false),
                granted_by = table.Column<Guid>(type: "uuid", nullable: true),
                granted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_platform_role_assignments", x => new { x.user_id, x.role_id });
                table.ForeignKey(
                    name: "fk_platform_role_assignments_roles_role_id",
                    column: x => x.role_id,
                    principalSchema: "identity",
                    principalTable: "roles",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_platform_role_assignments_users_granted_by",
                    column: x => x.granted_by,
                    principalSchema: "identity",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_platform_role_assignments_users_user_id",
                    column: x => x.user_id,
                    principalSchema: "identity",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "role_permissions",
            schema: "identity",
            columns: table => new
            {
                role_id = table.Column<Guid>(type: "uuid", nullable: false),
                permission_id = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_role_permissions", x => new { x.role_id, x.permission_id });
                table.ForeignKey(
                    name: "fk_role_permissions_permissions_permission_id",
                    column: x => x.permission_id,
                    principalSchema: "identity",
                    principalTable: "permissions",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_role_permissions_roles_role_id",
                    column: x => x.role_id,
                    principalSchema: "identity",
                    principalTable: "roles",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "refresh_tokens",
            schema: "identity",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                session_id = table.Column<Guid>(type: "uuid", nullable: false),
                token_hash = table.Column<string>(type: "text", nullable: false),
                replaced_by_id = table.Column<Guid>(type: "uuid", nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_refresh_tokens", x => x.id);
                table.CheckConstraint("ck_refresh_tokens_expiry", "expires_at > created_at");
                table.ForeignKey(
                    name: "fk_refresh_tokens_refresh_tokens_replaced_by_id",
                    column: x => x.replaced_by_id,
                    principalSchema: "identity",
                    principalTable: "refresh_tokens",
                    principalColumn: "id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "fk_refresh_tokens_sessions_session_id",
                    column: x => x.session_id,
                    principalSchema: "identity",
                    principalTable: "sessions",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "verification_codes",
            schema: "identity",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                contact_id = table.Column<Guid>(type: "uuid", nullable: false),
                purpose = table.Column<string>(type: "text", nullable: false),
                code_hash = table.Column<string>(type: "text", nullable: false),
                attempt_count = table.Column<int>(type: "integer", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                consumed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_verification_codes", x => x.id);
                table.CheckConstraint("ck_verification_codes_attempt_count", "attempt_count >= 0");
                table.CheckConstraint("ck_verification_codes_expiry", "expires_at > created_at");
                table.CheckConstraint("ck_verification_codes_purpose", "purpose IN ('verify_contact', 'reset_password', 'login')");
                table.ForeignKey(
                    name: "fk_verification_codes_user_contacts_contact_id",
                    column: x => x.contact_id,
                    principalSchema: "identity",
                    principalTable: "user_contacts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "membership_roles",
            schema: "identity",
            columns: table => new
            {
                membership_id = table.Column<Guid>(type: "uuid", nullable: false),
                role_id = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_membership_roles", x => new { x.membership_id, x.role_id });
                table.ForeignKey(
                    name: "fk_membership_roles_memberships_membership_id",
                    column: x => x.membership_id,
                    principalSchema: "identity",
                    principalTable: "memberships",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_membership_roles_roles_role_id",
                    column: x => x.role_id,
                    principalSchema: "identity",
                    principalTable: "roles",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.InsertData(
            schema: "identity",
            table: "countries",
            column: "iso_code",
            values: new object[]
            {
                "AD",
                "AE",
                "AF",
                "AG",
                "AI",
                "AL",
                "AM",
                "AO",
                "AQ",
                "AR",
                "AS",
                "AT",
                "AU",
                "AW",
                "AX",
                "AZ",
                "BA",
                "BB",
                "BD",
                "BE",
                "BF",
                "BG",
                "BH",
                "BI",
                "BJ",
                "BL",
                "BM",
                "BN",
                "BO",
                "BQ",
                "BR",
                "BS",
                "BT",
                "BV",
                "BW",
                "BY",
                "BZ",
                "CA",
                "CC",
                "CD",
                "CF",
                "CG",
                "CH",
                "CI",
                "CK",
                "CL",
                "CM",
                "CN",
                "CO",
                "CR",
                "CU",
                "CV",
                "CW",
                "CX",
                "CY",
                "CZ",
                "DE",
                "DJ",
                "DK",
                "DM",
                "DO",
                "DZ",
                "EC",
                "EE",
                "EG",
                "EH",
                "ER",
                "ES",
                "ET",
                "FI",
                "FJ",
                "FK",
                "FM",
                "FO",
                "FR",
                "GA",
                "GB",
                "GD",
                "GE",
                "GF",
                "GG",
                "GH",
                "GI",
                "GL",
                "GM",
                "GN",
                "GP",
                "GQ",
                "GR",
                "GS",
                "GT",
                "GU",
                "GW",
                "GY",
                "HK",
                "HM",
                "HN",
                "HR",
                "HT",
                "HU",
                "ID",
                "IE",
                "IL",
                "IM",
                "IN",
                "IO",
                "IQ",
                "IR",
                "IS",
                "IT",
                "JE",
                "JM",
                "JO",
                "JP",
                "KE",
                "KG",
                "KH",
                "KI",
                "KM",
                "KN",
                "KP",
                "KR",
                "KW",
                "KY",
                "KZ",
                "LA",
                "LB",
                "LC",
                "LI",
                "LK",
                "LR",
                "LS",
                "LT",
                "LU",
                "LV",
                "LY",
                "MA",
                "MC",
                "MD",
                "ME",
                "MF",
                "MG",
                "MH",
                "MK",
                "ML",
                "MM",
                "MN",
                "MO",
                "MP",
                "MQ",
                "MR",
                "MS",
                "MT",
                "MU",
                "MV",
                "MW",
                "MX",
                "MY",
                "MZ",
                "NA",
                "NC",
                "NE",
                "NF",
                "NG",
                "NI",
                "NL",
                "NO",
                "NP",
                "NR",
                "NU",
                "NZ",
                "OM",
                "PA",
                "PE",
                "PF",
                "PG",
                "PH",
                "PK",
                "PL",
                "PM",
                "PN",
                "PR",
                "PS",
                "PT",
                "PW",
                "PY",
                "QA",
                "RE",
                "RO",
                "RS",
                "RU",
                "RW",
                "SA",
                "SB",
                "SC",
                "SD",
                "SE",
                "SG",
                "SH",
                "SI",
                "SJ",
                "SK",
                "SL",
                "SM",
                "SN",
                "SO",
                "SR",
                "SS",
                "ST",
                "SV",
                "SX",
                "SY",
                "SZ",
                "TC",
                "TD",
                "TF",
                "TG",
                "TH",
                "TJ",
                "TK",
                "TL",
                "TM",
                "TN",
                "TO",
                "TR",
                "TT",
                "TV",
                "TW",
                "TZ",
                "UA",
                "UG",
                "UM",
                "US",
                "UY",
                "UZ",
                "VA",
                "VC",
                "VE",
                "VG",
                "VI",
                "VN",
                "VU",
                "WF",
                "WS",
                "YE",
                "YT",
                "ZA",
                "ZM",
                "ZW"
            });

        migrationBuilder.InsertData(
            schema: "identity",
            table: "identifier_types",
            column: "code",
            values: new object[]
            {
                "iqama",
                "national_id",
                "passport"
            });

        migrationBuilder.InsertData(
            schema: "identity",
            table: "organization_types",
            column: "code",
            values: new object[]
            {
                "laboratory",
                "pharmacy",
                "platform",
                "provider"
            });

        migrationBuilder.InsertData(
            schema: "identity",
            table: "relationship_types",
            column: "code",
            values: new object[]
            {
                "child",
                "guardian",
                "other",
                "parent",
                "self",
                "spouse"
            });

        migrationBuilder.InsertData(
            schema: "identity",
            table: "roles",
            columns: new[] { "id", "code", "organization_type_code", "scope" },
            values: new object[,]
            {
                { new Guid("019a0000-0000-7000-8000-000000000001"), "platform_admin", null, "platform" },
                { new Guid("019a0000-0000-7000-8000-000000000002"), "org_admin", null, "organization" },
                { new Guid("019a0000-0000-7000-8000-000000000003"), "doctor", "provider", "organization" },
                { new Guid("019a0000-0000-7000-8000-000000000004"), "pharmacist", "pharmacy", "organization" },
                { new Guid("019a0000-0000-7000-8000-000000000005"), "lab_staff", "laboratory", "organization" }
            });

        migrationBuilder.CreateIndex(
            name: "ix_external_logins_provider_provider_subject",
            schema: "identity",
            table: "external_logins",
            columns: new[] { "provider", "provider_subject" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_external_logins_user_id_provider",
            schema: "identity",
            table: "external_logins",
            columns: new[] { "user_id", "provider" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_legal_documents_type_locale_version",
            schema: "identity",
            table: "legal_documents",
            columns: new[] { "type", "locale", "version" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_membership_roles_role_id",
            schema: "identity",
            table: "membership_roles",
            column: "role_id");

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

        migrationBuilder.CreateIndex(
            name: "ix_mfa_factors_user_id_type",
            schema: "identity",
            table: "mfa_factors",
            columns: new[] { "user_id", "type" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_organization_identifiers_organization_id_type",
            schema: "identity",
            table: "organization_identifiers",
            columns: new[] { "organization_id", "type" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_organization_identifiers_type_value",
            schema: "identity",
            table: "organization_identifiers",
            columns: new[] { "type", "value" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_organizations_parent_id",
            schema: "identity",
            table: "organizations",
            column: "parent_id");

        migrationBuilder.CreateIndex(
            name: "ix_organizations_type_code",
            schema: "identity",
            table: "organizations",
            column: "type_code");

        migrationBuilder.CreateIndex(
            name: "ix_outbox_messages_unprocessed",
            schema: "identity",
            table: "outbox_messages",
            column: "occurred_at",
            filter: "processed_at IS NULL");

        migrationBuilder.CreateIndex(
            name: "ix_permissions_code",
            schema: "identity",
            table: "permissions",
            column: "code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_person_identifiers_issuing_country_code",
            schema: "identity",
            table: "person_identifiers",
            column: "issuing_country_code");

        migrationBuilder.CreateIndex(
            name: "ux_person_identifiers_one_per_type",
            schema: "identity",
            table: "person_identifiers",
            columns: new[] { "person_id", "identifier_type_code", "issuing_country_code" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ux_person_identifiers_value",
            schema: "identity",
            table: "person_identifiers",
            columns: new[] { "identifier_type_code", "issuing_country_code", "value" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_platform_role_assignments_granted_by",
            schema: "identity",
            table: "platform_role_assignments",
            column: "granted_by");

        migrationBuilder.CreateIndex(
            name: "ix_platform_role_assignments_role_id",
            schema: "identity",
            table: "platform_role_assignments",
            column: "role_id");

        migrationBuilder.CreateIndex(
            name: "ix_refresh_tokens_replaced_by_id",
            schema: "identity",
            table: "refresh_tokens",
            column: "replaced_by_id",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_refresh_tokens_session_id",
            schema: "identity",
            table: "refresh_tokens",
            column: "session_id");

        migrationBuilder.CreateIndex(
            name: "ix_refresh_tokens_token_hash",
            schema: "identity",
            table: "refresh_tokens",
            column: "token_hash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_role_permissions_permission_id",
            schema: "identity",
            table: "role_permissions",
            column: "permission_id");

        migrationBuilder.CreateIndex(
            name: "ix_roles_code",
            schema: "identity",
            table: "roles",
            column: "code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_roles_organization_type_code",
            schema: "identity",
            table: "roles",
            column: "organization_type_code");

        migrationBuilder.CreateIndex(
            name: "ix_security_events_occurred_at",
            schema: "identity",
            table: "security_events",
            column: "occurred_at");

        migrationBuilder.CreateIndex(
            name: "ix_security_events_user_id_occurred_at",
            schema: "identity",
            table: "security_events",
            columns: new[] { "user_id", "occurred_at" });

        migrationBuilder.CreateIndex(
            name: "ix_sessions_active_by_user",
            schema: "identity",
            table: "sessions",
            column: "user_id",
            filter: "revoked_at IS NULL");

        migrationBuilder.CreateIndex(
            name: "ix_sessions_impersonator_user_id",
            schema: "identity",
            table: "sessions",
            column: "impersonator_user_id");

        migrationBuilder.CreateIndex(
            name: "ix_user_consents_legal_document_id",
            schema: "identity",
            table: "user_consents",
            column: "legal_document_id");

        migrationBuilder.CreateIndex(
            name: "ix_user_contacts_channel_value",
            schema: "identity",
            table: "user_contacts",
            columns: new[] { "channel", "value" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ux_user_contacts_one_primary_per_channel",
            schema: "identity",
            table: "user_contacts",
            columns: new[] { "user_id", "channel" },
            unique: true,
            filter: "is_primary");

        migrationBuilder.CreateIndex(
            name: "ix_user_person_links_granted_by",
            schema: "identity",
            table: "user_person_links",
            column: "granted_by");

        migrationBuilder.CreateIndex(
            name: "ix_user_person_links_relationship_code",
            schema: "identity",
            table: "user_person_links",
            column: "relationship_code");

        migrationBuilder.CreateIndex(
            name: "ux_user_person_links_one_active_link",
            schema: "identity",
            table: "user_person_links",
            columns: new[] { "user_id", "person_id" },
            unique: true,
            filter: "valid_to IS NULL");

        migrationBuilder.CreateIndex(
            name: "ux_user_person_links_one_self_per_person",
            schema: "identity",
            table: "user_person_links",
            column: "person_id",
            unique: true,
            filter: "relationship_code = 'self' AND valid_to IS NULL");

        migrationBuilder.CreateIndex(
            name: "ux_user_person_links_one_self_per_user",
            schema: "identity",
            table: "user_person_links",
            column: "user_id",
            unique: true,
            filter: "relationship_code = 'self' AND valid_to IS NULL");

        migrationBuilder.CreateIndex(
            name: "ix_verification_codes_open",
            schema: "identity",
            table: "verification_codes",
            columns: new[] { "contact_id", "purpose" },
            filter: "consumed_at IS NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "external_logins",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "membership_roles",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "mfa_factors",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "organization_identifiers",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "organization_names",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "outbox_messages",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "password_credentials",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "person_identifiers",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "person_names",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "platform_role_assignments",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "refresh_tokens",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "role_permissions",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "security_events",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "user_consents",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "user_person_links",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "verification_codes",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "memberships",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "countries",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "identifier_types",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "sessions",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "permissions",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "roles",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "legal_documents",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "persons",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "relationship_types",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "user_contacts",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "organizations",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "users",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "organization_types",
            schema: "identity");

        migrationBuilder.AlterDatabase()
            .OldAnnotation("Npgsql:PostgresExtension:citext", ",,");
    }
}
