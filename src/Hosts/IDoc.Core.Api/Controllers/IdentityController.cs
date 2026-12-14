using IDoc.BuildingBlocks.Security;
using IDoc.Contracts.Identity;
using IDoc.Contracts.PlatformAdmins;
using IDoc.Contracts.SecurityEvents;
using IDoc.Identity.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Security.Claims;

namespace IDoc.Core.Api.Controllers;


[ApiController]
[Route("api/identity")]


public sealed class IdentityController : ControllerBase
{
    private readonly IIdentityAuthService _identityAuthService;
    private readonly IFamilyLinkService _familyLinkService;

    private readonly IPlatformAdminService _platformAdminService;

    ISecurityEventQueryService _securityEventQueryService;


    public IdentityController(IIdentityAuthService identityAuthService, IFamilyLinkService familyLinkService, IPlatformAdminService platformAdminService, ISecurityEventQueryService securityEventQueryService)
    {
        _identityAuthService = identityAuthService;
        _familyLinkService = familyLinkService;
        _platformAdminService = platformAdminService;
        _securityEventQueryService = securityEventQueryService;

    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthTokenResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken ct)
    {
        var (ip, userAgent) = GetRequestMetadata();
        var result = await _identityAuthService.LoginAsync(request, ip, userAgent, ct);

        if (!result.IsSuccess || result.Tokens is null)
        {
            return Unauthorized(new { message = result.ErrorMessage ?? "Invalid email or password." });
        }

        return Ok(result.Tokens);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthTokenResponse>> Refresh(
        [FromBody] RefreshTokenRequest request,
        CancellationToken ct)
    {

        var (ip, userAgent) = GetRequestMetadata();
        var result = await _identityAuthService.RefreshAsync(request, ip, userAgent, ct);

        if (!result.IsSuccess || result.Tokens is null)
        {
            return Unauthorized(new { message = result.ErrorMessage ?? "Invalid refresh token." });
        }

        return Ok(result.Tokens);
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout(
        [FromBody] LogoutRequest request,
        CancellationToken ct)
    {
        var (ip, userAgent) = GetRequestMetadata();
        var rawUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        Guid? userId = Guid.TryParse(rawUserId, out var parsedId) ? parsedId : null;

        await _identityAuthService.LogoutAsync(request, userId, ip, userAgent, ct);
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<CurrentUserResponse>> Me(CancellationToken ct)
    {
        var rawUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        Guid? userId = Guid.TryParse(rawUserId, out var parsedId) ? parsedId : null;

        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid or missing user identifier in token." });
        }

        var currentUser = await _identityAuthService.GetCurrentUserAsync(userId.Value, ct);
        if (currentUser is null)
        {
            return NotFound(new { message = "User account not found." });
        }

        return Ok(currentUser);
    }

    [HttpPost("me/family-links")]
    [Authorize]
    public async Task<ActionResult<FamilyLinkResponse>> AddFamilyLink(
        [FromBody] AddFamilyLinkRequest request,
        CancellationToken ct)
    {
        var rawUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        Guid? userId = Guid.TryParse(rawUserId, out var parsedId) ? parsedId : null;
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid or missing user identifier in token." });
        }

        var result = await _familyLinkService.AddFamilyLinkAsync(userId.Value, request, ct);
        if (!result.IsSuccess || result.Link is null)
        {
            return result.StatusCode switch
            {
                StatusCodes.Status404NotFound => NotFound(new { message = result.ErrorMessage ?? "Target person or user profile not found." }),
                StatusCodes.Status409Conflict => Conflict(new { message = result.ErrorMessage ?? "An active family link already exists." }),
                _ => BadRequest(new { message = result.ErrorMessage ?? "Unable to add family link." })
            };
        }

        return CreatedAtAction(
            nameof(EndFamilyLink),
            new { linkId = result.Link.LinkId },
            result.Link);
    }

    [HttpDelete("me/family-links/{linkId:guid}")]
    [Authorize]
    public async Task<IActionResult> EndFamilyLink(
        [FromRoute] Guid linkId,
        CancellationToken ct)
    {
        var rawUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        Guid? userId = Guid.TryParse(rawUserId, out var parsedId) ? parsedId : null;
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid or missing user identifier in token." });
        }

        var result = await _familyLinkService.EndFamilyLinkAsync(userId.Value, linkId, ct);
        if (!result.IsSuccess)
        {
            return result.StatusCode switch
            {
                StatusCodes.Status404NotFound => NotFound(new { message = result.ErrorMessage ?? "Family link not found." }),
                StatusCodes.Status409Conflict => Conflict(new { message = result.ErrorMessage ?? "Family link is already ended." }),
                _ => BadRequest(new { message = result.ErrorMessage ?? "Unable to end family link." })
            };
        }

        return NoContent();
    }

    [HttpPost("platform-admins")]
    [Authorize(Policy = AuthPolicies.PlatformAdmin)]
    [ProducesResponseType(typeof(PlatformAdminResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GrantPlatformAdmin(
        [FromBody] GrantPlatformAdminRequest request,
        CancellationToken cancellationToken)
    {
        var actorId = GetActorId();
        var result = await _platformAdminService.GrantAsync(request.UserId, actorId, cancellationToken);

        if (!result.IsSuccess)
        {
            return StatusCode(
                result.StatusCode,
                new { message = result.ErrorMessage });
        }

        return CreatedAtAction(
            nameof(GrantPlatformAdmin),
            new { userId = result.Value!.UserId },
            result.Value);
    }

    [HttpDelete("platform-admins/{userId:guid}")]
    [Authorize(Policy = AuthPolicies.PlatformAdmin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RevokePlatformAdmin(
        [FromRoute] Guid userId,
        CancellationToken cancellationToken)
    {
        var actorId = GetActorId();
        var result = await _platformAdminService.RevokeAsync(userId, actorId, cancellationToken);

        if (!result.IsSuccess)
        {
            return StatusCode(
                result.StatusCode,
                new { message = result.ErrorMessage });
        }

        return NoContent();
    }




    [HttpGet("admin/security-events")]
    [Authorize(Policy = AuthPolicies.PlatformAdmin)]
    [ProducesResponseType(typeof(SecurityEventsListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetSecurityEvents(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var result = await _securityEventQueryService.GetSecurityEventsAsync(
            page,
            pageSize,
            cancellationToken);

        if (!result.IsSuccess)
        {
            return StatusCode(
                result.StatusCode,
                new { message = result.ErrorMessage });
        }

        return Ok(result.Value);
    }


    private Guid? GetActorId()
    {
        var rawId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        return Guid.TryParse(rawId, out var id) ? id : null;
    }

    private (IPAddress? IpAddress, string? UserAgent) GetRequestMetadata() =>
        (HttpContext.Connection.RemoteIpAddress, Request.Headers.UserAgent.ToString());
}