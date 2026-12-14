using IDoc.Contracts.Memberships;
using IDoc.Identity.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace IDoc.Core.Api.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/memberships")]

    public sealed class MembershipsController(IMembershipService membershipService) : ControllerBase
    {

        [HttpPost]
        [ProducesResponseType(typeof(MembershipResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]

        public async Task<IActionResult> Create(
            [FromBody] CreateMembershipRequest request,
            CancellationToken cancellationToken)
        {

            var actorId = GetActorId(User);
            var result = await membershipService.CreateAsync(request, actorId, cancellationToken);

            if (!result.IsSuccess)
            {
                var message = result.ErrorMessage; // or result.ErrorMessage / result.Error?.Description / string.Join("; ", result.Errors)

                return result.StatusCode switch // or result.Status / result.ErrorType
                {
                    StatusCodes.Status404NotFound => NotFound(new { message }),
                    StatusCodes.Status409Conflict => Conflict(new { message }),
                    _ => BadRequest(new { message })
                };
            }

            return StatusCode(StatusCodes.Status201Created, result.Value);
        }

        private static Guid? GetActorId(ClaimsPrincipal user)
        {
            var rawId = user.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? user.FindFirstValue("sub");

            return Guid.TryParse(rawId, out var parsed) ? parsed : null;
        }
    }
}
