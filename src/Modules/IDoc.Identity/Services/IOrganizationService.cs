using IDoc.BuildingBlocks.Domain;
using IDoc.Contracts.Organizations;
using IDoc.Identity.Domain.Organizations;
using IDoc.Identity.Persistence;
using Microsoft.EntityFrameworkCore;



namespace IDoc.Identity.Services
{
    public interface IOrganizationService
    {
        Task<ServiceResult<PagedOrganizationsResponse>> ListAsync(
            int page,
            int pageSize,
            string? status,
            string? typeCode,
            Guid? parentId,
            string? search,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<OrganizationResponse>> CreateAsync(
            CreateOrganizationRequest request,
            Guid? actorId,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<OrganizationResponse>> SuspendAsync(
            Guid id,
            Guid? actorId,
            CancellationToken cancellationToken = default);
    }

    internal sealed class OrganizationService(IdentityDbContext dbContext) : IOrganizationService
    {
        private const int MaxNameLength = 200;
        private static readonly HashSet<string> AllowedLocales = ["ar", "en"];

        public async Task<ServiceResult<PagedOrganizationsResponse>> ListAsync(
            int page,
            int pageSize,
            string? status,
            string? typeCode,
            Guid? parentId,
            string? search,
            CancellationToken cancellationToken = default)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var organizationNames = dbContext.Set<OrganizationName>().AsNoTracking();
            var organizationIdentifiers = dbContext.Set<OrganizationIdentifier>().AsNoTracking();

            var query = dbContext.Organizations
                .AsNoTracking()
                .Where(o => o.DeletedAt == null);

            if (!string.IsNullOrWhiteSpace(status))
            {
                if (!Enum.TryParse<OrganizationStatus>(status.Trim(), ignoreCase: true, out var parsedStatus))
                {
                    return ServiceResult<PagedOrganizationsResponse>.BadRequest(
                        $"Invalid organization status '{status}'.");
                }

                query = query.Where(o => o.Status == parsedStatus);
            }

            if (!string.IsNullOrWhiteSpace(typeCode))
            {
                var normalizedType = typeCode.Trim().ToLowerInvariant();
                query = query.Where(o => o.TypeCode == normalizedType);
            }

            if (parentId.HasValue)
            {
                query = query.Where(o => o.ParentId == parentId.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = $"%{search.Trim()}%";
                query = query.Where(o =>
                    organizationNames.Any(n =>
                        n.OrganizationId == o.Id && EF.Functions.ILike(n.Name, term)) ||
                    organizationIdentifiers.Any(i =>
                        i.OrganizationId == o.Id && EF.Functions.ILike(i.Value, term)));
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var pageIds = await query
                .OrderByDescending(o => o.CreatedAt)
                .ThenBy(o => o.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(o => o.Id)
                .ToListAsync(cancellationToken);

            if (pageIds.Count == 0)
            {
                return ServiceResult<PagedOrganizationsResponse>.Ok(
                    new PagedOrganizationsResponse(page, pageSize, totalCount, []));
            }

            var orgs = await dbContext.Organizations
                .AsNoTracking()
                .Where(o => pageIds.Contains(o.Id))
                .ToListAsync(cancellationToken);

            var nameEntities = await organizationNames
                .Where(n => pageIds.Contains(n.OrganizationId))
                .ToListAsync(cancellationToken);

            var namesByOrg = nameEntities
                .GroupBy(n => n.OrganizationId)
                .ToDictionary(
                    g => g.Key,
                    g => (IReadOnlyList<OrganizationNameDto>)g
                        .Select(n => new OrganizationNameDto(FormatLocale(n.Locale), n.Name))
                        .ToList());

            var identifierRows = await organizationIdentifiers
                .Where(i => pageIds.Contains(i.OrganizationId))
                .Select(i => new
                {
                    i.Id,
                    i.OrganizationId,
                    i.Type,
                    i.Value,
                    i.ExpiresOn
                })
                .ToListAsync(cancellationToken);

            var identifiersByOrg = identifierRows
                .GroupBy(i => i.OrganizationId)
                .ToDictionary(
                    g => g.Key,
                    g => (IReadOnlyList<OrganizationIdentifierDto>)g
                        .Select(i => new OrganizationIdentifierDto(
                            i.Id,
                            FormatIdentifierType(i.Type),
                            i.Value,
                            i.ExpiresOn))
                        .ToList());

            var orderMap = pageIds
                .Select((id, index) => new { id, index })
                .ToDictionary(x => x.id, x => x.index);

            var items = orgs
                .OrderBy(o => orderMap[o.Id])
                .Select(o => MapToResponse(
                    o,
                    namesByOrg.GetValueOrDefault(o.Id, []),
                    identifiersByOrg.GetValueOrDefault(o.Id, [])))
                .ToList();

            return ServiceResult<PagedOrganizationsResponse>.Ok(
                new PagedOrganizationsResponse(page, pageSize, totalCount, items));
        }

        public async Task<ServiceResult<OrganizationResponse>> CreateAsync(
            CreateOrganizationRequest request,
            Guid? actorId,
            CancellationToken cancellationToken = default)
        {
            var typeCode = request.TypeCode.Trim().ToLowerInvariant();

            var validTypeExists = await dbContext.OrganizationTypes
                .AsNoTracking()
                .AnyAsync(t => t.Code == typeCode, cancellationToken);

            if (!validTypeExists)
            {
                return ServiceResult<OrganizationResponse>.BadRequest(
                    $"Invalid organization type_code '{request.TypeCode}'.");
            }

            if (request.ParentId.HasValue)
            {
                var parentExists = await dbContext.Organizations
                    .AsNoTracking()
                    .AnyAsync(o => o.Id == request.ParentId.Value && o.DeletedAt == null, cancellationToken);

                if (!parentExists)
                {
                    return ServiceResult<OrganizationResponse>.BadRequest(
                        $"Parent organization '{request.ParentId}' was not found.");
                }
            }

            var cleanedNames = request.Names
                .Where(n => !string.IsNullOrWhiteSpace(n.Locale) && !string.IsNullOrWhiteSpace(n.Name))
                .Select(n => new OrganizationNameDto(
                    n.Locale.Trim().ToLowerInvariant(),
                    n.Name.Trim()))
                .ToList();

            if (cleanedNames.Count == 0)
            {
                return ServiceResult<OrganizationResponse>.BadRequest(
                    "At least one valid name with locale ('ar' or 'en') and name is required.");
            }

            if (cleanedNames.Any(n => !AllowedLocales.Contains(n.Locale)))
            {
                return ServiceResult<OrganizationResponse>.BadRequest(
                    "Unsupported locale. Only 'ar' and 'en' are allowed.");
            }

            if (cleanedNames.Any(n => n.Name.Length > MaxNameLength))
            {
                return ServiceResult<OrganizationResponse>.BadRequest(
                    $"Organization name must not exceed {MaxNameLength} characters.");
            }

            if (cleanedNames.GroupBy(n => n.Locale).Any(g => g.Count() > 1))
            {
                return ServiceResult<OrganizationResponse>.BadRequest(
                    "Duplicate locales are not allowed for the same organization.");
            }

            var rawIdentifiers = request.Identifiers ?? [];
            var parsedIdentifiers = new List<(OrganizationIdentifierType Type, string Value, DateOnly? ExpiresOn)>(
                rawIdentifiers.Count);

            foreach (var item in rawIdentifiers)
            {
                if (string.IsNullOrWhiteSpace(item.Value))
                {
                    return ServiceResult<OrganizationResponse>.BadRequest(
                        "Every identifier must provide both type and value.");
                }

                if (!TryParseIdentifierType(item.Type, out var parsedType))
                {
                    return ServiceResult<OrganizationResponse>.BadRequest(
                        $"Invalid identifier type '{item.Type}'.");
                }

                parsedIdentifiers.Add((parsedType, item.Value.Trim(), item.ExpiresOn));
            }

            await using var tx = await dbContext.Database.BeginTransactionAsync(cancellationToken);

            var organization = new Organization
            {
                TypeCode = typeCode,
                ParentId = request.ParentId,
                Status = OrganizationStatus.Active,
                DeletedAt = null
            };

            dbContext.Organizations.Add(organization);
            await dbContext.SaveChangesAsync(cancellationToken);

            var nameEntities = cleanedNames.Select(n => new OrganizationName
            {
                OrganizationId = organization.Id,
                Locale = ParseLocale(n.Locale),
                Name = n.Name
            }).ToList();

            var identifierEntities = parsedIdentifiers.Select(i => new OrganizationIdentifier
            {
                OrganizationId = organization.Id,
                Type = i.Type,
                Value = i.Value,
                ExpiresOn = i.ExpiresOn
            }).ToList();

            dbContext.Set<OrganizationName>().AddRange(nameEntities);
            dbContext.Set<OrganizationIdentifier>().AddRange(identifierEntities);

            await dbContext.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);

            var response = MapToResponse(
                organization,
                cleanedNames,
                identifierEntities
                    .Select(i => new OrganizationIdentifierDto(
                        i.Id,
                        FormatIdentifierType(i.Type),
                        i.Value,
                        i.ExpiresOn))
                    .ToList());

            return ServiceResult<OrganizationResponse>.Created(response);
        }

        public async Task<ServiceResult<OrganizationResponse>> SuspendAsync(
            Guid id,
            Guid? actorId,
            CancellationToken cancellationToken = default)
        {
            var organization = await dbContext.Organizations
                .FirstOrDefaultAsync(o => o.Id == id && o.DeletedAt == null, cancellationToken);

            if (organization is null)
            {
                return ServiceResult<OrganizationResponse>.NotFound(
                    $"Organization '{id}' was not found.");
            }

            if (organization.Status != OrganizationStatus.Suspended)
            {
                organization.Status = OrganizationStatus.Suspended;
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            var nameEntities = await dbContext.Set<OrganizationName>()
                .AsNoTracking()
                .Where(n => n.OrganizationId == id)
                .ToListAsync(cancellationToken);

            var names = nameEntities
                .Select(n => new OrganizationNameDto(FormatLocale(n.Locale), n.Name))
                .ToList();

            var identifierRows = await dbContext.Set<OrganizationIdentifier>()
                .AsNoTracking()
                .Where(i => i.OrganizationId == id)
                .Select(i => new
                {
                    i.Id,
                    i.Type,
                    i.Value,
                    i.ExpiresOn
                })
                .ToListAsync(cancellationToken);

            var identifiers = identifierRows
                .Select(i => new OrganizationIdentifierDto(
                    i.Id,
                    FormatIdentifierType(i.Type),
                    i.Value,
                    i.ExpiresOn))
                .ToList();

            return ServiceResult<OrganizationResponse>.Ok(MapToResponse(organization, names, identifiers));
        }

        private static string FormatIdentifierType(OrganizationIdentifierType type) =>
            type.ToString().ToLowerInvariant();

        private static bool TryParseIdentifierType(string? rawType, out OrganizationIdentifierType result)
        {
            result = default;

            if (string.IsNullOrWhiteSpace(rawType))
            {
                return false;
            }

            var compact = rawType
                .Trim()
                .Replace("_", string.Empty)
                .Replace("-", string.Empty)
                .Replace(" ", string.Empty);

            return Enum.TryParse(compact, ignoreCase: true, out result);
        }

        private static Locale ParseLocale(string locale) =>
            Enum.Parse<Locale>(locale, ignoreCase: true);

        private static string FormatLocale(Locale locale) =>
            locale.ToString().ToLowerInvariant();

        private static OrganizationResponse MapToResponse(
            Organization org,
            IReadOnlyList<OrganizationNameDto> names,
            IReadOnlyList<OrganizationIdentifierDto> identifiers) =>
            new(
                org.Id,
                org.TypeCode,
                org.ParentId,
                org.Status.ToString().ToLowerInvariant(),
                org.CreatedAt,
                org.UpdatedAt,
                names,
                identifiers);
    }
}