using IDoc.BuildingBlocks.Domain;

namespace IDoc.Identity.Domain.Organizations;


/// <summary>A clinic, pharmacy, lab, or iDoc itself. <see cref="ParentId"/> links a branch to its group.</summary>
internal sealed class Organization : AuditableEntity
{
    public string TypeCode { get; set; } = null!;
    public Guid? ParentId { get; set; }
    public OrganizationStatus Status { get; set; } = OrganizationStatus.Pending;
    public DateTimeOffset? DeletedAt { get; set; }

    public List<OrganizationName> Names { get; } = [];
    public List<OrganizationIdentifier> Identifiers { get; } = [];
}


internal enum OrganizationStatus
{
    Pending,
    Active,
    Suspended,
}

internal sealed class OrganizationName
{
    public Guid OrganizationId { get; set; }
    public Locale Locale { get; set; }
    public string Name { get; set; } = null!;
}

internal sealed class OrganizationIdentifier : AuditableEntity
{
    public Guid OrganizationId { get; set; }
    public OrganizationIdentifierType Type { get; set; }
    public string Value { get; set; } = null!;
    public DateOnly? ExpiresOn { get; set; }
}

internal enum OrganizationIdentifierType
{
    CommercialRegistration,
    Vat,
    MohLicense,
}
