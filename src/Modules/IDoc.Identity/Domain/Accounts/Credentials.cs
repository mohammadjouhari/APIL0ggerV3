
using IDoc.BuildingBlocks.Domain;

namespace IDoc.Identity.Domain.Accounts;



internal sealed class PasswordCredential
{
    public Guid UserId { get; set; }
    public string PasswordHash { get; set; } = null!;
    public string HashAlgorithm { get; set; } = null!;
    public bool MustChange { get; set; }
    public DateTimeOffset ChangedAt { get; set; }
}

/// <summary>A sign-in through an outside provider such as Google, Apple, or Nafath.</summary>
internal sealed class ExternalLogin : AuditableEntity
{
    public Guid UserId { get; set; }
    public string Provider { get; set; } = null!;
    public string ProviderSubject { get; set; } = null!;
}

internal sealed class MfaFactor : AuditableEntity
{
    public Guid UserId { get; set; }
    public MfaFactorType Type { get; set; }

    /// <summary>The TOTP secret, encrypted by the application. Null for SMS.</summary>
    public byte[]? SecretEncrypted { get; set; }

    public DateTimeOffset? VerifiedAt { get; set; }
}

internal enum MfaFactorType
{
    Totp,
    Sms,
}

internal sealed class VerificationCode : Entity
{
    public Guid ContactId { get; set; }
    public VerificationPurpose Purpose { get; set; }
    public string CodeHash { get; set; } = null!;
    public int AttemptCount { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? ConsumedAt { get; set; }
}

internal enum VerificationPurpose
{
    VerifyContact,
    ResetPassword,
    Login,
}
