using IDoc.Contracts.Organizations;
using IDoc.Contracts.SecurityEvents;
using IDoc.Identity.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;



namespace IDoc.Identity.Services
{
    public interface ISecurityEventQueryService
    {
        Task<ServiceResult<SecurityEventsListResponse>> GetSecurityEventsAsync(
            int page = 1,
            int pageSize = 50,
            CancellationToken cancellationToken = default);
    }

    internal sealed class SecurityEventQueryService(
    IdentityDbContext dbContext, IHttpContextAccessor httpContextAccessor) : ISecurityEventQueryService
    {
        private const int MaxPageSize = 200;

        public async Task<ServiceResult<SecurityEventsListResponse>> GetSecurityEventsAsync(
            int page = 1,
            int pageSize = 50,
            CancellationToken cancellationToken = default)
        {
            if (page < 1)
            {
                return ServiceResult<SecurityEventsListResponse>.BadRequest(
                    "Page must be greater than or equal to 1.");
            }

            if (pageSize < 1 || pageSize > MaxPageSize)
            {
                return ServiceResult<SecurityEventsListResponse>.BadRequest(
                    $"PageSize must be between 1 and {MaxPageSize}.");
            }

            var query = dbContext.SecurityEvents.AsNoTracking();

            var totalCount = await query.CountAsync(cancellationToken);

            var rows = await query
                .OrderByDescending(e => e.OccurredAt)
                .ThenByDescending(e => e.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(e => new
                {
                    e.Id,
                    e.UserId,
                    e.ActorUserId,
                    e.Type,
                    e.OccurredAt
                })
                .ToListAsync(cancellationToken);

            var metadata = JsonSerializer.Serialize(new
            {
                source = "identity-api",
                endpoint = "/api/identity/login",
                reason = "invalid_credentials"
            });
            var clientIp = GetClientIp(httpContextAccessor.HttpContext);

            var items = rows
                .Select(r => new SecurityEventItemResponse(
                    r.Id,
                    r.UserId,
                    r.ActorUserId,
                    MapEventTypeName(r.Type),
                    r.OccurredAt, metadata, clientIp))
                .ToList();

            return ServiceResult<SecurityEventsListResponse>.Ok(
                new SecurityEventsListResponse(items, page, pageSize, totalCount));
        }
        private static string GetClientIp(HttpContext? httpContext)
        {
            if (httpContext is null)
                return string.Empty;

            // If behind Cloudflare, NGINX, or a reverse proxy, check forwarded headers first
            var forwardedFor = httpContext.Request.Headers["X-Forwarded-For"].FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(forwardedFor))
            {
                var firstIp = forwardedFor.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(firstIp))
                    return firstIp;
            }

            var cfIp = httpContext.Request.Headers["CF-Connecting-IP"].FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(cfIp))
                return cfIp.Trim();

            return httpContext.Connection.RemoteIpAddress?.ToString() ?? string.Empty;
        }
        private static string MapEventTypeName(object typeValue)
        {
            if (typeValue is int code)
            {
                return MapCodeToName(code);
            }

            var raw = typeValue?.ToString()?.Trim();
            if (string.IsNullOrEmpty(raw))
            {
                return "login_succeeded";
            }

            if (int.TryParse(raw, out var numericCode))
            {
                return MapCodeToName(numericCode);
            }

            return raw.ToLowerInvariant() switch
            {
                "login_succeeded" or "loginsucceeded" => "login_succeeded",
                "login_failed" or "loginfailed" => "login_failed",
                "logout" => "logout",
                "account_locked" or "accountlocked" => "account_locked",
                "password_changed" or "passwordchanged" => "password_changed",
                "password_reset_requested" or "passwordresetrequested" => "password_reset_requested",
                "contact_verified" or "contactverified" => "contact_verified",
                "mfa_enabled" or "mfaenabled" => "mfa_enabled",
                "mfa_disabled" or "mfadisabled" => "mfa_disabled",
                "session_revoked" or "sessionrevoked" => "session_revoked",
                "refresh_token_reused" or "refreshtokenreused" => "refresh_token_reused",
                "token_refresh_failed" or "tokenrefreshfailed" => "token_refresh_failed",
                "refresh_token_null" or "refreshtokennull" => "refresh_token_null",
                "token_refreshed" or "tokenrefreshed" => "token_refreshed",
                "role_granted" or "rolegranted" => "role_granted",
                "role_revoked" or "rolerevoked" => "role_revoked",
                "impersonation_started" or "impersonationstarted" => "impersonation_started",
                "impersonation_ended" or "impersonationended" => "impersonation_ended",
                _ => "login_succeeded"
            };
        }

        private static string MapCodeToName(int code) => code switch
        {
            0 => "login_succeeded",
            1 => "login_failed",
            2 => "logout",
            3 => "account_locked",
            4 => "password_changed",
            5 => "password_reset_requested",
            6 => "contact_verified",
            7 => "mfa_enabled",
            8 => "mfa_disabled",
            9 => "session_revoked",
            10 => "refresh_token_reused",
            11 => "token_refresh_failed",
            12 => "refresh_token_null",
            13 => "token_refreshed",
            14 => "role_granted",
            15 => "role_revoked",
            16 => "impersonation_started",
            17 => "impersonation_ended",
            _ => "login_succeeded"
        };
    }
}
