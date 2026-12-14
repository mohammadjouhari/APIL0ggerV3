using IDoc.BuildingBlocks.Security;
using IDoc.Contracts.AdminUsers;
using IDoc.Identity.Domain.Accounts;
using IDoc.Identity.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace IDoc.Core.Api.Controllers
{
    [ApiController]
    [Route("api/identity/admin/users")]
    [Authorize(Policy = AuthPolicies.PlatformAdmin)]
    [Tags("Admin Users")]

    public sealed class AdminUsersController(IAdminUserService adminUserService) : ControllerBase
    {



        // GET /api/identity/admin/users?page=1&pageSize=20&search=...&status=...
        [HttpGet]
        [ProducesResponseType(typeof(PagedResult<AdminUserSummaryResponse>), StatusCodes.Status200OK)]
        public async Task<ActionResult<PagedResult<AdminUserSummaryResponse>>> List(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] string? search = null,
            [FromQuery] string? status = null,
            CancellationToken ct = default)
        {
            var result = await adminUserService.ListAsync(page, pageSize, search, status, ct);
            return Ok(result);
        }

        // GET /api/identity/admin/users/{id:guid}
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(AdminUserDetailResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<AdminUserDetailResponse>> GetById(
            [FromRoute] Guid id,
            CancellationToken ct = default)
        {
            var user = await adminUserService.GetByIdAsync(id, ct);
            if (user is null)
                return NotFound();

            return Ok(user);
        }

        // POST /api/identity/admin/users
        [HttpPost]
        [ProducesResponseType(typeof(AdminUserDetailResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<AdminUserDetailResponse>> Create(
            [FromBody] CreateAdminUserRequest request,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(request.Email) ||
                string.IsNullOrWhiteSpace(request.Password) ||
                string.IsNullOrWhiteSpace(request.FullName))
            {
                ModelState.AddModelError(nameof(request), "Email, Password, and FullName are required.");
                return ValidationProblem(ModelState);
            }

            var actorId = TryGetActorUserId(User);

            try
            {
                var created = await adminUserService.CreateAsync(request, actorId, ct);
                return CreatedAtAction(nameof(GetById), new { id = created.UserId }, created);
            }
            catch (DuplicateUserEmailException ex)
            {
                return Conflict(new ProblemDetails
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = "Duplicate Email",
                    Detail = ex.Message
                });
            }
            catch (InvalidRoleException ex)
            {
                return BadRequest(new ProblemDetails
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Invalid Role",
                    Detail = ex.Message
                });
            }
        }

        // POST /api/identity/admin/users/{id:guid}/disable
        [HttpPost("{id:guid}/disable")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Disable(
            [FromRoute] Guid id,
            CancellationToken ct = default)
        {
            var actorId = TryGetActorUserId(User);
            var disabled = await adminUserService.DisableAsync(id, actorId, ct);

            if (!disabled)
                return NotFound();

            return NoContent();
        }

        private static Guid? TryGetActorUserId(ClaimsPrincipal user)
        {
            var rawId = user.FindFirstValue("sub") ?? user.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(rawId, out var id) ? id : null;
        }
    }
}
