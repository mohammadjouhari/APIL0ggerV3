using IDoc.BuildingBlocks.Domain;

namespace IDoc.Identity.Domain.Accounts;

/// <summary>A login account. The human it belongs to is a <see cref="People.Person"/>.</summary>
/// 

internal sealed class User : AuditableEntity
{
    public UserStatus Status { get; set; } = UserStatus.Pending;
    public Locale PreferredLocale { get; set; } = Locale.Ar;
    public int FailedLoginCount { get; set; }
    public DateTimeOffset? LockedUntil { get; set; }
    public DateTimeOffset? LastLoginAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public List<UserContact> Contacts { get; } = [];
    public PasswordCredential? PasswordCredential { get; set; }
    public List<ExternalLogin> ExternalLogins { get; } = [];
    public List<MfaFactor> MfaFactors { get; } = [];
}

internal enum UserStatus
{
    Pending,
    Active,
    Locked,
    Disabled,
}
