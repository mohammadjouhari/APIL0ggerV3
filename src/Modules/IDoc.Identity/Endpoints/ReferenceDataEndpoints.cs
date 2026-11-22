using IDoc.Identity.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace IDoc.Identity.Endpoints;

internal static class ReferenceDataEndpoints
{
    public static void Map(RouteGroupBuilder routes)
    {
        routes.MapGet("/reference-data", GetReferenceData)
            .WithSummary("Codes the apps need for registration and profile forms. Labels are translated by the client.");
    }

    private static async Task<Ok<ReferenceDataResponse>> GetReferenceData(
        IdentityDbContext database,
        CancellationToken cancellationToken)
    {
        var countries = await database.Countries
            .OrderBy(country => country.IsoCode)
            .Select(country => country.IsoCode)
            .ToListAsync(cancellationToken);

        var identifierTypes = await database.IdentifierTypes
            .OrderBy(type => type.Code)
            .Select(type => type.Code)
            .ToListAsync(cancellationToken);

        var relationshipTypes = await database.RelationshipTypes
            .OrderBy(type => type.Code)
            .Select(type => type.Code)
            .ToListAsync(cancellationToken);

        return TypedResults.Ok(new ReferenceDataResponse(countries, identifierTypes, relationshipTypes));
    }
}

internal sealed record ReferenceDataResponse(
    IReadOnlyList<string> Countries,
    IReadOnlyList<string> IdentifierTypes,
    IReadOnlyList<string> RelationshipTypes);
