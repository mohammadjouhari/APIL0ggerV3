using IDoc.BuildingBlocks.Domain;
using IDoc.Contracts.Identity;

namespace IDoc.Identity.Domain.Access;



internal sealed class Role : Entity
{
    public const string PlatformAdmin = PlatformRoles.Admin;
    public const string OrganizationAdmin = "org_admin";
    public const string Doctor = "doctor";
    public const string Pharmacist = "pharmacist";
    public const string LabStaff = "lab_staff";

    public string Code { get; set; } = null!;
    public RoleScope Scope { get; set; }

    /// <summary>The only organization type this role can be granted in. Null means any type.</summary>
    public string? OrganizationTypeCode { get; set; }

    public List<RolePermission> Permissions { get; } = [];
}

internal enum RoleScope
{
    Platform,
    Organization,
}

internal sealed class Permission : Entity
{
    /// <summary>For example <c>pharmacy.orders.read</c>.</summary>
    public string Code { get; set; } = null!;

    public string Service { get; set; } = null!;
}

internal sealed class RolePermission
{
    public Guid RoleId { get; set; }
    public Guid PermissionId { get; set; }
}

/// <summary>A user's job at one organization. The roles it grants are in <see cref="Roles"/>.</summary>
internal sealed class Membership : AuditableEntity
{
    public Guid UserId { get; set; }
    public Guid OrganizationId { get; set; }
    public MembershipStatus Status { get; set; } = MembershipStatus.Invited;
    public DateOnly? StartedOn { get; set; }
    public DateOnly? EndedOn { get; set; }

    public List<MembershipRole> Roles { get; } = [];
}

internal enum MembershipStatus
{
    Invited,
    Active,
    Suspended,
    Ended,
}

internal sealed class MembershipRole
{
    public Guid MembershipId { get; set; }
    public Guid RoleId { get; set; }
}

/// <summary>An iDoc staff role that is not tied to any organization.</summary>
internal sealed class PlatformRoleAssignment
{
    public Guid UserId { get; set; }
    public Guid RoleId { get; set; }
    public Guid? GrantedBy { get; set; }
    public DateTimeOffset GrantedAt { get; set; }
}
