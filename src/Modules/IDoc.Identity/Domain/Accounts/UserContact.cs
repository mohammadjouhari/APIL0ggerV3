using IDoc.BuildingBlocks.Domain;

namespace IDoc.Identity.Domain.Accounts;

/// <summary>An email address or phone number a user signs in with or is reached at.</summary>
/// 

internal sealed class UserContact : AuditableEntity
{
    public Guid UserId { get; set; }
    public ContactChannel Channel { get; set; }

    /// <summary>Lower-case email, or phone in E.164 format such as <c>+966501234567</c>.</summary>
    public string Value { get; set; } = null!;

    public bool IsPrimary { get; set; }
    public DateTimeOffset? VerifiedAt { get; set; }
}

internal enum ContactChannel
{
    Email,
    Phone,
}
