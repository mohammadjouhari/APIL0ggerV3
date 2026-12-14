using IDoc.Contracts.Organizations;
using IDoc.Identity.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace IDoc.Core.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]

public sealed class OrganizationsController(IOrganizationService organizationService) : ControllerBase
{
    [HttpGet]


    public async Task<ActionResult<PagedOrganizationsResponse>> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? status = null,
        [FromQuery] string? typeCode = null,
        [FromQuery] Guid? parentId = null,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        var result = await organizationService.ListAsync(
            page,
            pageSize,
            status,
            typeCode,
            parentId,
            search,
            cancellationToken);

        return ToActionResult(result);
    }

    [HttpPost]
    public async Task<ActionResult<OrganizationResponse>> Create(
        [FromBody] CreateOrganizationRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await organizationService.CreateAsync(
            request,
            GetCurrentUserId(),
            cancellationToken);

        if (!result.IsSuccess)
        {
            return ToErrorResult(result);
        }

        return CreatedAtAction(nameof(List), new { id = result.Value!.Id }, result.Value);
    }

    [HttpPost("{id:guid}/suspend")]
    public async Task<ActionResult<OrganizationResponse>> Suspend(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var result = await organizationService.SuspendAsync(
            id,
            GetCurrentUserId(),
            cancellationToken);

        return ToActionResult(result);
    }

    private Guid? GetCurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(raw, out var userId) ? userId : null;
    }

    private ActionResult<T> ToActionResult<T>(ServiceResult<T> result)
    {
        if (result.IsSuccess)
        {
            return Ok(result.Value);
        }

        return ToErrorResult(result);
    }

    private ActionResult ToErrorResult<T>(ServiceResult<T> result) =>
     result.StatusCode switch
     {
         StatusCodes.Status400BadRequest => BadRequest(new { message = result.ErrorMessage }),
         StatusCodes.Status404NotFound => NotFound(new { message = result.ErrorMessage }),
         StatusCodes.Status409Conflict => Conflict(new { message = result.ErrorMessage }),
         > 0 => StatusCode(result.StatusCode, new { message = result.ErrorMessage }),
         _ => StatusCode(StatusCodes.Status500InternalServerError, new { message = result.ErrorMessage })
     };
}