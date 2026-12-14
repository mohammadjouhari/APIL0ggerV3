using IDoc.BuildingBlocks.Persistence;
using IDoc.Identity.Domain.Access;
using IDoc.Identity.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;


namespace IDoc.Identity.Admin;



internal static class RoleAdminEndpoints
{
    public static void Map(RouteGroupBuilder routes)
    {
        routes.MapGet("/roles", GetRoles)
            .WithSummary("All roles, with the organization type each one can be granted in.");
    }

    private static async Task<Ok<List<RoleResponse>>> GetRoles(
        IdentityDbContext database,
        CancellationToken cancellationToken)
    {
        var roles = await database.Roles
            .OrderBy(role => role.Code)
            .Select(role => new { role.Id, role.Code, role.Scope, role.OrganizationTypeCode })
            .ToListAsync(cancellationToken);

        return TypedResults.Ok(roles
            .Select(role => new RoleResponse(
                role.Id,
                role.Code,
                SnakeCaseEnum<RoleScope>.Format(role.Scope),
                role.OrganizationTypeCode))
            .ToList());
    }
}

internal sealed record RoleResponse(Guid Id, string Code, string Scope, string? OrganizationTypeCode);
