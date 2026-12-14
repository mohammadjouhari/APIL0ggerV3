using IDoc.Contracts.Identity;
using System;
using System.Collections.Generic;
using System.Net;
using System.Text;



namespace IDoc.Identity.Services
{
    public enum AuthFailureReason
    {
        InvalidCredentials,
        AccountInactive,
        InvalidRefreshToken,
        RefreshTokenRevoked,
        RefreshTokenExpired
    }

    public sealed record AuthResult(
        bool IsSuccess,
        AuthTokenResponse? Tokens = null,
        AuthFailureReason? FailureReason = null,
        string? ErrorMessage = null)
    {
        public static AuthResult Success(AuthTokenResponse tokens) =>
            new(true, tokens);

        public static AuthResult Failure(AuthFailureReason reason, string message) =>
            new(false, null, reason, message);
    }

    public interface IIdentityAuthService
    {
        Task<AuthResult> LoginAsync(
            LoginRequest request,
            IPAddress? ipAddress,
            string? userAgent,
            CancellationToken ct = default);

        Task<AuthResult> RefreshAsync(
            RefreshTokenRequest request,
            IPAddress? ipAddress,
            string? userAgent,
            CancellationToken ct = default);

        Task LogoutAsync(
            LogoutRequest request,
            Guid? userId,
            IPAddress? ipAddress,
            string? userAgent,
            CancellationToken ct = default);

        Task<CurrentUserResponse?> GetCurrentUserAsync(Guid userId, CancellationToken ct = default);
    }
}
