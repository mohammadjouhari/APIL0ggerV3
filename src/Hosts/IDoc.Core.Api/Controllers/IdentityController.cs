using System.Net;
using System.Security.Claims;
using IDoc.Contracts.Identity;
using IDoc.Identity.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IDoc.Core.Api.Controllers;

[ApiController]
[Route("api/identity")]
public sealed class IdentityController : ControllerBase
{
    private readonly IIdentityAuthService _identityAuthService;
    private readonly IFamilyLinkService _familyLinkService;

    public IdentityController(IIdentityAuthService identityAuthService, IFamilyLinkService familyLinkService)
    {
        _identityAuthService = identityAuthService;
        _familyLinkService = familyLinkService;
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

    private (IPAddress? IpAddress, string? UserAgent) GetRequestMetadata() =>
        (HttpContext.Connection.RemoteIpAddress, Request.Headers.UserAgent.ToString());
}