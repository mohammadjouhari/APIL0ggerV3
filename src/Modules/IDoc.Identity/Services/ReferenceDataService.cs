using IDoc.Identity.Persistence;
using Microsoft.EntityFrameworkCore;


namespace IDoc.Identity.Services;

public interface IReferenceDataService
{
    Task<ReferenceDataResponse> GetAsync(CancellationToken cancellationToken);
}



public sealed record ReferenceDataResponse(
    IReadOnlyList<string> Countries,
    IReadOnlyList<string> IdentifierTypes,
    IReadOnlyList<string> RelationshipTypes);

internal sealed class ReferenceDataService(IdentityDbContext database) : IReferenceDataService
{
    public async Task<ReferenceDataResponse> GetAsync(CancellationToken cancellationToken)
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

        return new ReferenceDataResponse(countries, identifierTypes, relationshipTypes);
    }
}
