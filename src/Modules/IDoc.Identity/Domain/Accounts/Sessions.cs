using System.Net;
using IDoc.BuildingBlocks.Domain;

namespace IDoc.Identity.Domain.Accounts;

/// <summary>One sign-in on one device.</summary>
/// 
internal sealed class Session : Entity
{

    public Guid UserId { get; set; }

    /// <summary>The admin who signed in as <see cref="UserId"/>, when this is an impersonation session.</summary>
    public Guid? ImpersonatorUserId { get; set; }

    public string ClientApp { get; set; } = null!;
    public IPAddress? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset LastSeenAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }

    public List<RefreshToken> RefreshTokens { get; } = [];
}

/// <summary>
/// A refresh token in a rotation chain. Reusing a token that already has a
/// <see cref="ReplacedById"/> means it was stolen, and the whole session is revoked.
/// </summary>
internal sealed class RefreshToken : Entity
{
    public Guid SessionId { get; set; }
    public string TokenHash { get; set; } = null!;
    public Guid? ReplacedById { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
}
