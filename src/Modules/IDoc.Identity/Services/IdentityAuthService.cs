
using IDoc.Contracts.Identity;
using IDoc.Identity.Domain.Accounts;
using IDoc.Identity.Domain.Compliance;
using IDoc.Identity.Persistence;
using IDoc.Identity.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.NetworkInformation;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;



namespace IDoc.Identity.Services;

internal sealed class IdentityAuthService : IIdentityAuthService
{
    private readonly IdentityDbContext _dbContext;
    private readonly IPasswordVerifier _passwordVerifier;
    private readonly TimeProvider _timeProvider;

    private readonly IConfiguration _configuration;

    public IdentityAuthService(
        IdentityDbContext dbContext,
        IPasswordVerifier passwordVerifier,
        IConfiguration configuration,
        TimeProvider? timeProvider = null)
    {
        _dbContext = dbContext;
        _passwordVerifier = passwordVerifier;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _configuration = configuration;
    }

    public async Task<AuthResult> LoginAsync(
        LoginRequest request,
        IPAddress? ipAddress,
        string? userAgent,
        CancellationToken ct = default)
    {
        var now = _timeProvider.GetUtcNow();
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var user = await _dbContext.Users
     .Include(u => u.PasswordCredential)
     .Include(u => u.Contacts)
     .FirstOrDefaultAsync(
         u => u.Contacts.Any(c =>
             c.Channel == ContactChannel.Email &&
             c.Value != null &&
             c.Value.ToLower() == normalizedEmail),
         ct);

        if (user is null || string.IsNullOrWhiteSpace(user.PasswordCredential?.PasswordHash))
        {
            await AddSecurityEventAsync(
                type: SecurityEventType.LoginFailed,
                userId: user?.Id,
                actorUserId: null,
                sessionId: null,
                ipAddress: ipAddress,
                userAgent: userAgent,
                occurredAt: now,
                metadata: JsonSerializer.Serialize(new
                {
                    reason = user is null ? "user_not_found" : "missing_password_credential"
                }),
                ct: ct);

            await _dbContext.SaveChangesAsync(ct);
            return AuthResult.Failure(AuthFailureReason.InvalidCredentials, "Invalid email or password.");
        }

        if (!_passwordVerifier.Verify(user, request.Password))
        {
            await AddSecurityEventAsync(
                type: SecurityEventType.LoginFailed,
                userId: user.Id,
                actorUserId: null,
                sessionId: null,
                ipAddress: ipAddress,
                userAgent: userAgent,
                occurredAt: now,
                metadata: JsonSerializer.Serialize(new { reason = "invalid_credentials" }),
                ct: ct);

            await _dbContext.SaveChangesAsync(ct);
            return AuthResult.Failure(AuthFailureReason.InvalidCredentials, "Invalid email or password.");
        }

        if (user.Status != UserStatus.Active)
        {
            await AddSecurityEventAsync(
                type: SecurityEventType.LoginFailed,
                userId: user.Id,
                actorUserId: null,
                sessionId: null,
                ipAddress: ipAddress,
                userAgent: userAgent,
                occurredAt: now,
                metadata: JsonSerializer.Serialize(new
                {
                    reason = "account_not_active",
                    status = user.Status.ToString()
                }),
                ct: ct);

            await _dbContext.SaveChangesAsync(ct);
            return AuthResult.Failure(AuthFailureReason.AccountInactive, "User account is not active.");
        }

        var now2 = DateTimeOffset.UtcNow;
        
        var session = new Session
        {
            UserId = user.Id,
            ClientApp = "IDoc.Client",
            CreatedAt = now2,
            LastSeenAt = now2,
            RevokedAt = null
        };

        _dbContext.Set<Session>().Add(session);
        var tokens = await IssueTokensForSessionAsync(user, session.Id, now, ct);

        await AddSecurityEventAsync(
            type: SecurityEventType.LoginSucceeded,
            userId: user.Id,
            actorUserId: null,
            sessionId: session.Id,
            ipAddress: ipAddress,
            userAgent: userAgent,
            occurredAt: now,
            metadata: null,
            ct: ct);

        await _dbContext.SaveChangesAsync(ct);
        return AuthResult.Success(tokens);
    }

    public async Task<AuthResult> RefreshAsync(
        RefreshTokenRequest request,
        IPAddress? ipAddress,
        string? userAgent,
        CancellationToken ct = default)
    {
        var now = _timeProvider.GetUtcNow();
        var tokenHash = HashToken(request.RefreshToken);
        var jwtSection = _configuration.GetSection("Jwt");
        var rawDays = jwtSection["RefreshTokenDays"];

        var refreshTokenDays = double.TryParse(
            rawDays,
            NumberStyles.Number,
            CultureInfo.InvariantCulture,
            out var parsedDays) && parsedDays > 0
            ? parsedDays
            : 7;
        var existingToken = await _dbContext.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, ct);

        if (existingToken is null)
        {
            await AddSecurityEventAsync(
                type: SecurityEventType.RefreshTokenNull,
                userId: null,
                actorUserId: null,
                sessionId: null,
                ipAddress: ipAddress,
                userAgent: userAgent,
                occurredAt: now,
                metadata: JsonSerializer.Serialize(new { reason = "token_not_found" }),
                ct: ct);

            await _dbContext.SaveChangesAsync(ct);
            return AuthResult.Failure(AuthFailureReason.InvalidRefreshToken, "Invalid refresh token.");
        }

        if (existingToken.RevokedAt is not null)
        {
            await RevokeSessionTokensAsync(existingToken.SessionId, now, ct);

            await AddSecurityEventAsync(
                type: SecurityEventType.RefreshTokenReused,
                userId: null,
                actorUserId: null,
                sessionId: existingToken.SessionId,
                ipAddress: ipAddress,
                userAgent: userAgent,
                occurredAt: now,
                metadata: JsonSerializer.Serialize(new { revokedTokenId = existingToken.Id }),
                ct: ct);

            await _dbContext.SaveChangesAsync(ct);
            return AuthResult.Failure(AuthFailureReason.RefreshTokenRevoked, "Refresh token has been revoked.");
        }

        if (existingToken.ExpiresAt <= now)
        {
            existingToken.RevokedAt = now;

            await AddSecurityEventAsync(
                type: SecurityEventType.TokenRefreshFailed,
                userId: null,
                actorUserId: null,
                sessionId: existingToken.SessionId,
                ipAddress: ipAddress,
                userAgent: userAgent,
                occurredAt: now,
                metadata: JsonSerializer.Serialize(new { reason = "token_expired" }),
                ct: ct);

            await _dbContext.SaveChangesAsync(ct);
            return AuthResult.Failure(AuthFailureReason.RefreshTokenExpired, "Refresh token has expired.");
        }

        var rawNewRefreshToken = GenerateSecureRefreshToken();
        var newTokenEntity = new RefreshToken
        {
            SessionId = existingToken.SessionId,
            TokenHash = HashToken(rawNewRefreshToken),
            CreatedAt = now,
            ExpiresAt = now.AddDays(refreshTokenDays)
        };

        await _dbContext.RefreshTokens.AddAsync(newTokenEntity, ct);
        await _dbContext.SaveChangesAsync(ct);

        existingToken.RevokedAt = now;
        existingToken.ReplacedById = newTokenEntity.Id;

        var (accessToken, accessTokenExpiresAt) = GenerateAccessToken(existingToken.SessionId, now);

        await AddSecurityEventAsync(
            type: SecurityEventType.TokenRefreshed,
            userId: null,
            actorUserId: null,
            sessionId: existingToken.SessionId,
            ipAddress: ipAddress,
            userAgent: userAgent,
            occurredAt: now,
            metadata: null,
            ct: ct);

        await _dbContext.SaveChangesAsync(ct);

        return AuthResult.Success(new AuthTokenResponse(accessToken, rawNewRefreshToken, accessTokenExpiresAt));
    }

    public async Task LogoutAsync(
        LogoutRequest request,
        Guid? userId,
        IPAddress? ipAddress,
        string? userAgent,
        CancellationToken ct = default)
    {
        var now = _timeProvider.GetUtcNow();
        RefreshToken? token = null;

        if (!string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            var tokenHash = HashToken(request.RefreshToken);
            token = await _dbContext.RefreshTokens
                .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, ct);

            if (token is not null && token.RevokedAt is null)
            {
                token.RevokedAt = now;
            }
        }

        await AddSecurityEventAsync(
            type: SecurityEventType.Logout,
            userId: userId,
            actorUserId: null,
            sessionId: token?.SessionId,
            ipAddress: ipAddress,
            userAgent: userAgent,
            occurredAt: now,
            metadata: null,
            ct: ct);

        await _dbContext.SaveChangesAsync(ct);
    }

    private async Task<AuthTokenResponse> IssueTokensForSessionAsync(
        User user,
        Guid sessionId,
        DateTimeOffset now,
        CancellationToken ct)
    {
        var rawRefreshToken = GenerateSecureRefreshToken();
        var jwtSection = _configuration.GetSection("Jwt");
        var rawDays = jwtSection["RefreshTokenDays"];

        var refreshTokenDays = double.TryParse(
            rawDays,
            NumberStyles.Number,
            CultureInfo.InvariantCulture,
            out var parsedDays) && parsedDays > 0
            ? parsedDays
            : 7;




        await _dbContext.RefreshTokens.AddAsync(new RefreshToken
        {
            SessionId = sessionId,
            TokenHash = HashToken(rawRefreshToken),
            CreatedAt = now,
            ExpiresAt = now.AddDays(refreshTokenDays)
        }, ct);

        var roleCodes = await (
            from pra in _dbContext.PlatformRoleAssignments.AsNoTracking()
            join r in _dbContext.Roles.AsNoTracking() on pra.RoleId equals r.Id
            where pra.UserId == user.Id
            select r.Code
        ).Distinct().ToListAsync(ct);



        var (accessToken, expiresAt) = GenerateAccessToken(user, sessionId, now, roleCodes);
        return new AuthTokenResponse(accessToken, rawRefreshToken, expiresAt);
    }

    private (string Token, DateTimeOffset ExpiresAt) GenerateAccessToken(
    User user,
    Guid sessionId,
    DateTimeOffset now,
    IReadOnlyCollection<string> roleCodes)
    {
        var jwtSection = _configuration.GetSection("Jwt");
        var rawMinutes = jwtSection["AccessTokenMinutes"];
        var accessTokenMinutes = double.TryParse(
            rawMinutes,
            NumberStyles.Number,
            CultureInfo.InvariantCulture,
            out var parsedMinutes) && parsedMinutes > 0
            ? parsedMinutes
            : 60;

        var expiresAt = now.AddMinutes(accessTokenMinutes);


        var email = user.Contacts.FirstOrDefault(c => c.Channel == ContactChannel.Email)?.Value;
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new("sid", sessionId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        if (!string.IsNullOrWhiteSpace(email))
        {
            claims.Add(new Claim(JwtRegisteredClaimNames.Email, email));
        }

        foreach (var roleCode in roleCodes)
        {
            if (!string.IsNullOrWhiteSpace(roleCode))
            {
                claims.Add(new Claim("role", roleCode));
            }
        }

        return SignJwt(claims, now.UtcDateTime, expiresAt.UtcDateTime, expiresAt);
    }

    private (string Token, DateTimeOffset ExpiresAt) GenerateAccessToken(
        Guid sessionId,
        DateTimeOffset now)
    {
        var jwtSection = _configuration.GetSection("Jwt");
        var rawMinutes = jwtSection["AccessTokenMinutes"];
        var accessTokenMinutes = double.TryParse(
            rawMinutes,
            NumberStyles.Number,
            CultureInfo.InvariantCulture,
            out var parsedMinutes) && parsedMinutes > 0
            ? parsedMinutes
            : 60;
        var expiresAt = now.AddMinutes(accessTokenMinutes);

        var claims = new List<Claim>
        {
            new("sid", sessionId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        return SignJwt(claims, now.UtcDateTime, expiresAt.UtcDateTime, expiresAt);
    }

    private (string Token, DateTimeOffset ExpiresAt) SignJwt(
    List<Claim> claims,
    DateTime notBeforeUtc,
    DateTime expiresUtc,
    DateTimeOffset expiresAt)
    {
        var jwtSection = _configuration.GetSection("Jwt");
        var signingKey = jwtSection["SigningKey"]
            ?? throw new InvalidOperationException("Configuration key 'Jwt:SigningKey' is missing.");
        var issuer = jwtSection["Issuer"];
        var audience = jwtSection["Audience"];

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var tokenDescriptor = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            notBefore: notBeforeUtc,
            expires: expiresUtc,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(tokenDescriptor), expiresAt);
    }

    private async Task RevokeSessionTokensAsync(Guid sessionId, DateTimeOffset now, CancellationToken ct)
    {
        var activeTokens = await _dbContext.RefreshTokens
            .Where(rt => rt.SessionId == sessionId && rt.RevokedAt == null)
            .ToListAsync(ct);

        foreach (var activeToken in activeTokens)
        {
            activeToken.RevokedAt = now;
        }
    }

    private async Task AddSecurityEventAsync(
        SecurityEventType type,
        Guid? userId,
        Guid? actorUserId,
        Guid? sessionId,
        IPAddress? ipAddress,
        string? userAgent,
        DateTimeOffset occurredAt,
        string? metadata,
        CancellationToken ct)
    {
        await _dbContext.SecurityEvents.AddAsync(new SecurityEvent
        {
            Type = type,
            UserId = userId,
            ActorUserId = actorUserId,
            SessionId = sessionId,
            IpAddress = ipAddress,
            UserAgent = userAgent,
            OccurredAt = occurredAt,
            Metadata = metadata
        }, ct);
    }
    public async Task<CurrentUserResponse?> GetCurrentUserAsync(
    Guid userId,
    CancellationToken ct = default)
    {
        var userExists = await _dbContext.Users
            .AsNoTracking()
            .AnyAsync(u => u.Id == userId && u.DeletedAt == null, ct);

        if (!userExists)
        {
            return null;
        }
        var user = await _dbContext.Users
              .AsNoTracking()
              .Where(u => u.Id == userId && u.DeletedAt == null)
              .Select(u => new { u.Id, u.Status })
              .FirstOrDefaultAsync(ct);

        var personIds = await _dbContext.UserPersonLinks
            .AsNoTracking()
            .Where(upl => upl.UserId == userId)
            .Select(upl => upl.PersonId)
            .ToListAsync(ct);

        var personName = await _dbContext.Persons
            .AsNoTracking()
            .Where(p => personIds.Contains(p.Id) && p.DeletedAt == null)
            .SelectMany(p => p.Names)
            .Select(n => n.GivenName)
            .FirstOrDefaultAsync(name => !string.IsNullOrWhiteSpace(name), ct);

        var roles = await _dbContext.PlatformRoleAssignments
            .AsNoTracking()
            .Where(pra => pra.UserId == userId)
            .Join(
                _dbContext.Roles.AsNoTracking(),
                pra => pra.RoleId,
                r => r.Id,
                (pra, r) => r.Code)
            .Where(role => !string.IsNullOrWhiteSpace(role))
            .Select(role => role!)
            .Distinct()
            .OrderBy(role => role)
            .ToListAsync(ct);

             return new CurrentUserResponse(
                userId: userId,
                Id: user.Id,
                Status: "",
                PersonName: personName?.Trim() ?? string.Empty,
                Names: new List<UserNameDto>(),
                OrganizationRoles: new List<UserOrganizationRoleDto>(),
                Roles: roles
            );
    }

    private static string GenerateSecureRefreshToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

    private static string HashToken(string rawToken) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));
}