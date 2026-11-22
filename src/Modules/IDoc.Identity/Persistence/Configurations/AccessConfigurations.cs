using IDoc.BuildingBlocks.Persistence;
using IDoc.Identity.Domain.Access;
using IDoc.Identity.Domain.Accounts;
using IDoc.Identity.Domain.Organizations;
using IDoc.Identity.Domain.Reference;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IDoc.Identity.Persistence.Configurations;

internal sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("roles", table =>
        {
            table.HasEnumCheck<Role, RoleScope>("scope");
            table.HasCheckConstraint(
                "ck_roles_platform_has_no_organization_type",
                "scope <> 'platform' OR organization_type_code IS NULL");
        });

        builder.Property(role => role.Code).HasMaxLength(50);
        builder.Property(role => role.Scope).HasSnakeCaseEnum();
        builder.Property(role => role.OrganizationTypeCode).HasMaxLength(50);

        builder.HasIndex(role => role.Code).IsUnique();

        builder.HasOne<OrganizationType>()
            .WithMany()
            .HasForeignKey(role => role.OrganizationTypeCode)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(role => role.Permissions)
            .WithOne()
            .HasForeignKey(grant => grant.RoleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasData(
            SeedRole("019a0000-0000-7000-8000-000000000001", Role.PlatformAdmin, RoleScope.Platform),
            SeedRole("019a0000-0000-7000-8000-000000000002", Role.OrganizationAdmin, RoleScope.Organization),
            SeedRole("019a0000-0000-7000-8000-000000000003", Role.Doctor, RoleScope.Organization, OrganizationType.Provider),
            SeedRole("019a0000-0000-7000-8000-000000000004", Role.Pharmacist, RoleScope.Organization, OrganizationType.Pharmacy),
            SeedRole("019a0000-0000-7000-8000-000000000005", Role.LabStaff, RoleScope.Organization, OrganizationType.Laboratory));
    }

    private static object SeedRole(string id, string code, RoleScope scope, string? organizationTypeCode = null) => new
    {
        Id = Guid.Parse(id),
        Code = code,
        Scope = scope,
        OrganizationTypeCode = organizationTypeCode,
    };
}

internal sealed class PermissionConfiguration : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> builder)
    {
        builder.ToTable("permissions");
        builder.Property(permission => permission.Code).HasMaxLength(100);
        builder.Property(permission => permission.Service).HasMaxLength(50);
        builder.HasIndex(permission => permission.Code).IsUnique();
    }
}

internal sealed class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> builder)
    {
        builder.ToTable("role_permissions");
        builder.HasKey(grant => new { grant.RoleId, grant.PermissionId });

        builder.HasOne<Permission>()
            .WithMany()
            .HasForeignKey(grant => grant.PermissionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class MembershipConfiguration : IEntityTypeConfiguration<Membership>
{
    public void Configure(EntityTypeBuilder<Membership> builder)
    {
        builder.ToTable("memberships", table =>
        {
            table.HasEnumCheck<Membership, MembershipStatus>("status");
            table.HasCheckConstraint(
                "ck_memberships_period",
                "ended_on IS NULL OR started_on IS NULL OR ended_on >= started_on");
        });

        builder.Property(membership => membership.Status).HasSnakeCaseEnum();

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(membership => membership.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Organization>()
            .WithMany()
            .HasForeignKey(membership => membership.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(membership => membership.Roles)
            .WithOne()
            .HasForeignKey(grant => grant.MembershipId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(membership => new { membership.UserId, membership.OrganizationId }).IsUnique();
    }
}

internal sealed class MembershipRoleConfiguration : IEntityTypeConfiguration<MembershipRole>
{
    public void Configure(EntityTypeBuilder<MembershipRole> builder)
    {
        builder.ToTable("membership_roles");
        builder.HasKey(grant => new { grant.MembershipId, grant.RoleId });

        builder.HasOne<Role>()
            .WithMany()
            .HasForeignKey(grant => grant.RoleId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class PlatformRoleAssignmentConfiguration : IEntityTypeConfiguration<PlatformRoleAssignment>
{
    public void Configure(EntityTypeBuilder<PlatformRoleAssignment> builder)
    {
        builder.ToTable("platform_role_assignments");
        builder.HasKey(assignment => new { assignment.UserId, assignment.RoleId });

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(assignment => assignment.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Role>()
            .WithMany()
            .HasForeignKey(assignment => assignment.RoleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(assignment => assignment.GrantedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
