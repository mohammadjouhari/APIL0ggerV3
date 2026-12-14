using System.Net;
using IDoc.BuildingBlocks.Domain;


namespace IDoc.Identity.Domain.Compliance;

/// <summary>One published version of the terms or privacy policy in one language.</summary>
internal sealed class LegalDocument : Entity
{
    public LegalDocumentType Type { get; set; }
    public string Version { get; set; } = null!;
    public Locale Locale { get; set; }
    public DateTimeOffset PublishedAt { get; set; }
    public string ContentUrl { get; set; } = null!;
}


internal enum LegalDocumentType
{
    Terms,
    Privacy,
}

internal sealed class UserConsent
{
    public Guid UserId { get; set; }
    public Guid LegalDocumentId { get; set; }
    public DateTimeOffset AcceptedAt { get; set; }
    public IPAddress? IpAddress { get; set; }
}

/// <summary>Append-only record of sign-ins, credential changes, role grants, and impersonation.</summary>
internal sealed class SecurityEvent
{
    public long Id { get; set; }
    public SecurityEventType Type { get; set; }

    /// <summary>The account the event is about.</summary>
    public Guid? UserId { get; set; }

    /// <summary>Who performed it, when that is someone else, such as an admin granting a role.</summary>
    public Guid? ActorUserId { get; set; }

    public Guid? SessionId { get; set; }
    public IPAddress? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public DateTimeOffset OccurredAt { get; set; }

    /// <summary>Extra JSON details. Never holds passwords, tokens, or codes.</summary>
    public string? Metadata { get; set; }
}

internal enum SecurityEventType
{
    LoginSucceeded,
    LoginFailed,
    Logout,
    AccountLocked,
    PasswordChanged,
    PasswordResetRequested,
    ContactVerified,
    MfaEnabled,
    MfaDisabled,
    SessionRevoked,
    RefreshTokenReused,
    TokenRefreshFailed,
    RefreshTokenNull,
    TokenRefreshed,
    RoleGranted,
    RoleRevoked,
    ImpersonationStarted,
    ImpersonationEnded,
}
