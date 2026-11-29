using System.Text.Json;
using IDoc.BuildingBlocks.Domain;
using IDoc.Contracts.AdminUsers;
using IDoc.Identity.Domain.Access;
using IDoc.Identity.Domain.Accounts;
using IDoc.Identity.Domain.Compliance;
using IDoc.Identity.Domain.People;
using IDoc.Identity.Persistence;
using IDoc.Identity.Security;
using Microsoft.EntityFrameworkCore;
namespace IDoc.Identity.Services
{
    public interface IAdminUserService
    {
        Task<PagedResult<AdminUserSummaryResponse>> ListAsync(
            int page,
            int pageSize,
            string? search,
            string? status,
            CancellationToken ct);

        Task<AdminUserDetailResponse?> GetByIdAsync(Guid userId, CancellationToken ct);

        Task<AdminUserDetailResponse> CreateAsync(
            CreateAdminUserRequest request,
            Guid? actorUserId,
            CancellationToken ct);

        Task<bool> DisableAsync(Guid userId, Guid? actorUserId, CancellationToken ct);
    }

    internal sealed class AdminUserService(
        IdentityDbContext db,
        IPasswordHasher passwordHasher,
        TimeProvider timeProvider) : IAdminUserService
    {
        public async Task<PagedResult<AdminUserSummaryResponse>> ListAsync(
            int page,
            int pageSize,
            string? search,
            string? status,
            CancellationToken ct)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 100);

            UserStatus? parsedStatus = null;
            if (!string.IsNullOrWhiteSpace(status) &&
                Enum.TryParse<UserStatus>(status.Trim(), ignoreCase: true, out var statusValue))
            {
                parsedStatus = statusValue;
            }

            var baseQuery =
                from u in db.Users.AsNoTracking()
                join link in db.UserPersonLinks.AsNoTracking() on u.Id equals link.UserId into links
                from link in links.DefaultIfEmpty()
                join p in db.Persons.AsNoTracking() on link.PersonId equals p.Id into persons
                from p in persons.DefaultIfEmpty()
                select new { User = u, Person = p };

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLowerInvariant();

                baseQuery = baseQuery.Where(x =>
                    db.UserContacts.Any(c =>
                        c.UserId == x.User.Id &&
                        c.Value.ToLower().Contains(term)) ||
                    (x.Person != null && x.Person.Names.Any(n =>
                        n.GivenName.ToLower().Contains(term) ||
                        (n.MiddleName != null && n.MiddleName.ToLower().Contains(term)) ||
                        n.FamilyName.ToLower().Contains(term))));
            }

            if (parsedStatus is not null)
            {
                var targetStatus = parsedStatus.Value;
                baseQuery = baseQuery.Where(x => x.User.Status == targetStatus);
            }

            var totalCount = await baseQuery.CountAsync(ct);

            var rows = await baseQuery
     .OrderByDescending(x => x.User.CreatedAt)
     .Skip((page - 1) * pageSize)
     .Take(pageSize)
     .Select(x => new
     {
         x.User.Id,
         Email = db.UserContacts
             .Where(c => c.UserId == x.User.Id && c.Channel == ContactChannel.Email)
             .OrderByDescending(c => c.IsPrimary)
             .Select(c => c.Value)
             .FirstOrDefault() ?? string.Empty,
         Name = x.Person != null
             ? x.Person.Names
                 .Select(n => new { n.GivenName, n.MiddleName, n.FamilyName })
                 .FirstOrDefault()
             : null,
         x.User.Status,
         Roles = (from pra in db.PlatformRoleAssignments
                  join r in db.Roles on pra.RoleId equals r.Id
                  where pra.UserId == x.User.Id
                  select r.Code).ToList(),
         x.User.CreatedAt
     })
     .ToListAsync(ct);

            var items = rows
                .Select(r => new AdminUserSummaryResponse(
                    r.Id,
                    r.Email,
                    FormatFullName(r.Name?.GivenName, r.Name?.MiddleName, r.Name?.FamilyName),
                    r.Status.ToString().ToLowerInvariant(),
                    r.Roles,
                    r.CreatedAt))
                .ToList();
            return new PagedResult<AdminUserSummaryResponse>(items, page, pageSize, totalCount);
        }

        public async Task<AdminUserDetailResponse?> GetByIdAsync(Guid userId, CancellationToken ct)
        {
            var user = await db.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId, ct);

            if (user is null)
                return null;

            var email = await db.UserContacts
                .AsNoTracking()
                .Where(c => c.UserId == userId && c.Channel == ContactChannel.Email)
                .OrderByDescending(c => c.IsPrimary)
                .Select(c => c.Value)
                .FirstOrDefaultAsync(ct) ?? string.Empty;

            var personId = await db.UserPersonLinks
                .AsNoTracking()
                .Where(l => l.UserId == userId)
                .OrderByDescending(l => l.RelationshipCode == "self")
                .Select(l => (Guid?)l.PersonId)
                .FirstOrDefaultAsync(ct);

            IReadOnlyList<PersonNameDetailResponse> names = Array.Empty<PersonNameDetailResponse>();
            PersonIdentifierDetailResponse? identifier = null;
            string? primaryGiven = null;
            string? primaryMiddle = null;
            string? primaryFamily = null;

            if (personId is not null)
            {
                var rawNames = await db.Persons
                    .AsNoTracking()
                    .Where(p => p.Id == personId.Value)
                    .SelectMany(p => p.Names)
                    .OrderByDescending(n => n.Locale == Locale.En)
                    .Select(n => new
                    {
                        n.Locale,
                        n.GivenName,
                        n.MiddleName,
                        n.FamilyName
                    })
                    .ToListAsync(ct);

                if (rawNames.Count > 0)
                {
                    primaryGiven = rawNames[0].GivenName;
                    primaryMiddle = rawNames[0].MiddleName;
                    primaryFamily = rawNames[0].FamilyName;

                    names = rawNames
                        .Select(n => new PersonNameDetailResponse(
                            n.Locale.ToString().ToLowerInvariant(),
                            n.GivenName,
                            n.MiddleName,
                            n.FamilyName))
                        .ToList();
                }

                identifier = await db.PersonIdentifiers
                    .AsNoTracking()
                    .Where(i => i.PersonId == personId.Value)
                    .Select(i => new PersonIdentifierDetailResponse(
                        i.IdentifierTypeCode,
                        i.IssuingCountryCode,
                        i.Value,
                        i.VerifiedAt))
                    .FirstOrDefaultAsync(ct);
            }

            var roles = await (
                from pra in db.PlatformRoleAssignments.AsNoTracking()
                join r in db.Roles.AsNoTracking() on pra.RoleId equals r.Id
                where pra.UserId == userId
                select r.Code
            ).ToListAsync(ct);

            var isDisabled = user.Status == UserStatus.Disabled;

            return new AdminUserDetailResponse(
                user.Id,
                email,
                FormatFullName(primaryGiven, primaryMiddle, primaryFamily),
                user.Status.ToString().ToLowerInvariant(),
                isDisabled,
                isDisabled ? user.UpdatedAt : null,
                roles,
                user.CreatedAt,
                personId,
                names,
                identifier);
        }

        public async Task<AdminUserDetailResponse> CreateAsync(
    CreateAdminUserRequest request,
    Guid? actorUserId,
    CancellationToken ct)
        {
            var normalizedEmail = request.Email.Trim().ToLowerInvariant();

            var emailExists = await db.UserContacts
                .AnyAsync(c => c.Channel == ContactChannel.Email && c.Value.ToLower() == normalizedEmail, ct);

            if (emailExists)
                throw new DuplicateUserEmailException(normalizedEmail);

            PersonIdentifier? identifierEntity = null;
            if (request.Identifier is not null)
            {
                var typeCode = request.Identifier.IdentifierTypeCode.Trim().ToLowerInvariant();
                var countryCode = request.Identifier.IssuingCountryCode.Trim().ToUpperInvariant();
                var idValue = request.Identifier.Value.Trim();

                if (string.IsNullOrWhiteSpace(typeCode) ||
                    string.IsNullOrWhiteSpace(countryCode) ||
                    string.IsNullOrWhiteSpace(idValue))
                {
                    throw new ArgumentException("IdentifierTypeCode, IssuingCountryCode, and Value are required.");
                }

                if (typeCode is not ("national_id" or "iqama"))
                    throw new ArgumentException($"Unsupported identifier type '{request.Identifier.IdentifierTypeCode}'.");

                // Align predicate columns with your pg_indexes unique index on identity.person_identifiers
                var duplicateId = await db.PersonIdentifiers
                    .AnyAsync(i => i.IdentifierTypeCode == typeCode && i.Value == idValue, ct);

                if (duplicateId)
                    throw new InvalidOperationException($"Identifier '{idValue}' is already assigned to another person.");

                identifierEntity = new PersonIdentifier
                {
                    IdentifierTypeCode = typeCode,
                    IssuingCountryCode = countryCode,
                    Value = idValue,
                    VerifiedAt = request.Identifier.VerifiedAt
                };
            }

            var now = timeProvider.GetUtcNow();
            var (fallbackGiven, fallbackMiddle, fallbackFamily) = SplitName(request.FullName);

            var person = new Person();

            if (request.Names is { Count: > 0 })
            {
                var seenLocales = new HashSet<Locale>();
                foreach (var item in request.Names)
                {
                    if (string.IsNullOrWhiteSpace(item.GivenName) || string.IsNullOrWhiteSpace(item.FamilyName))
                        throw new ArgumentException("GivenName and FamilyName are required for each person name.");

                    var locale = ParseLocale(item.Locale);
                    if (!seenLocales.Add(locale))
                        throw new ArgumentException($"Duplicate name entry for locale '{item.Locale}'.");

                    person.Names.Add(new PersonName
                    {
                        PersonId = person.Id,
                        Locale = locale,
                        GivenName = item.GivenName.Trim(),
                        MiddleName = string.IsNullOrWhiteSpace(item.MiddleName) ? null : item.MiddleName.Trim(),
                        FamilyName = item.FamilyName.Trim()
                    });
                }
            }
            else
            {
                person.Names.Add(new PersonName
                {
                    PersonId = person.Id,
                    Locale = Locale.En,
                    GivenName = fallbackGiven,
                    MiddleName = fallbackMiddle,
                    FamilyName = fallbackFamily
                });
            }

            if (identifierEntity is not null)
            {
                identifierEntity.PersonId = person.Id;
                person.Identifiers.Add(identifierEntity);
            }

            var user = new User
            {
                Status = UserStatus.Active,
            };

            var contact = new UserContact
            {
                UserId = user.Id,
                Channel = ContactChannel.Email,
                Value = normalizedEmail,
                IsPrimary = true,
                VerifiedAt = now
            };

            var link = new UserPersonLink
            {
                UserId = user.Id,
                PersonId = person.Id,
                RelationshipCode = "self",
                AccessLevel = PersonAccessLevel.Full,
                ValidFrom = DateOnly.FromDateTime(now.UtcDateTime),
                GrantedBy = actorUserId
            };

            var credential = new PasswordCredential
            {
                UserId = user.Id,
                PasswordHash = passwordHasher.Hash(request.Password),
                HashAlgorithm = passwordHasher.HashAlgorithmName,
            };

            db.Persons.Add(person);
            db.Users.Add(user);
            db.UserContacts.Add(contact);
            db.UserPersonLinks.Add(link);
            db.PasswordCredentials.Add(credential);

            var assignedRoles = new List<string>();
            if (!string.IsNullOrWhiteSpace(request.Role))
            {
                var roleCode = request.Role.Trim();
                var role = await db.Roles.FirstOrDefaultAsync(r => r.Code == roleCode, ct)
                    ?? throw new InvalidRoleException(roleCode);

                db.PlatformRoleAssignments.Add(new PlatformRoleAssignment
                {
                    UserId = user.Id,
                    RoleId = role.Id,
                });

                assignedRoles.Add(role.Code);
            }

            var metadataJson = JsonSerializer.Serialize(new
            {
                email = normalizedEmail,
                roles = assignedRoles
            });

            db.SecurityEvents.Add(new SecurityEvent
            {
                UserId = user.Id,
                ActorUserId = actorUserId,
                Type = SecurityEventType.RoleGranted,
                OccurredAt = now,
                Metadata = metadataJson
            });

            await db.SaveChangesAsync(ct);

            var primaryName = person.Names.FirstOrDefault(n => n.Locale == Locale.En) ?? person.Names[0];

            return new AdminUserDetailResponse(
                user.Id,
                normalizedEmail,
                FormatFullName(primaryName.GivenName, primaryName.MiddleName, primaryName.FamilyName),
                user.Status.ToString().ToLowerInvariant(),
                false,
                null,
                assignedRoles,
                user.CreatedAt);
        }

        private static Locale ParseLocale(string locale)
        {
            return locale.Trim().ToLowerInvariant() switch
            {
                "en" or "en-us" or "en-gb" => Locale.En,
                "ar" or "ar-jo" or "ar-sa" or "ar-ae" => Locale.Ar, // if Locale.Ar exists in your enum
                _ => Enum.TryParse<Locale>(locale, ignoreCase: true, out var parsed)
                    ? parsed
                    : throw new ArgumentException($"Unsupported locale '{locale}'.")
            };
        }

        public async Task<bool> DisableAsync(Guid userId, Guid? actorUserId, CancellationToken ct)
        {
            var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
            if (user is null)
                return false;

            var now = timeProvider.GetUtcNow();

            if (user.Status != UserStatus.Disabled)
            {
                user.Status = UserStatus.Disabled;
            }

            var activeTokens = await (
                    from rt in db.RefreshTokens
                    join s in db.Sessions on rt.SessionId equals s.Id
                    where s.UserId == userId && rt.RevokedAt == null
                    select rt
                ).ToListAsync(ct);

            foreach (var token in activeTokens)
            {
                token.RevokedAt = now;
            }
            var metadataJson = JsonSerializer.Serialize(new
            {
                reason = "admin_disabled",
                revokedTokenCount = activeTokens.Count
            });

            db.SecurityEvents.Add(new SecurityEvent
            {
                UserId = userId,
                ActorUserId = actorUserId,
                Type = SecurityEventType.SessionRevoked,
                OccurredAt = now,
                Metadata = metadataJson
            });
            await db.SaveChangesAsync(ct);
            return true;
        }

        private static string FormatFullName(string? givenName, string? middleName, string? familyName)
        {
            var parts = new[] { givenName, middleName, familyName }
                .Where(p => !string.IsNullOrWhiteSpace(p));
            return string.Join(" ", parts);
        }

        private static (string GivenName, string? MiddleName, string FamilyName) SplitName(string fullName)
        {
            var tokens = fullName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length == 0)
                return (string.Empty, null, string.Empty);
            if (tokens.Length == 1)
                return (tokens[0], null, string.Empty);
            if (tokens.Length == 2)
                return (tokens[0], null, tokens[1]);

            return (
                tokens[0],
                string.Join(" ", tokens[1..^1]),
                tokens[^1]
            );
        }
    }
    public sealed class DuplicateUserEmailException(string email)
        : Exception($"A user with email '{email}' already exists.");

    public sealed class InvalidRoleException(string roleName)
        : Exception($"Role '{roleName}' does not exist.");
}
