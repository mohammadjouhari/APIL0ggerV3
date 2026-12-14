using IDoc.BuildingBlocks.Domain;
using IDoc.Contracts.Identity;
using IDoc.Identity.Domain.People;
using IDoc.Identity.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Text;

namespace IDoc.Identity.Services

{
    public interface IFamilyLinkService
    {
        Task<FamilyLinkOperationResult> AddFamilyLinkAsync(
            Guid userId,
            AddFamilyLinkRequest request,
            CancellationToken ct = default);

        Task<FamilyLinkOperationResult> EndFamilyLinkAsync(
            Guid userId,
            Guid linkId,
            CancellationToken ct = default);
    }
    public sealed record FamilyLinkOperationResult(
    bool IsSuccess,
    int StatusCode,
    string? ErrorMessage = null,
    FamilyLinkResponse? Link = null)
    {
        public static FamilyLinkOperationResult Success(FamilyLinkResponse link, int statusCode = StatusCodes.Status201Created) =>
            new(true, statusCode, null, link);

        public static FamilyLinkOperationResult Ended(int statusCode = StatusCodes.Status204NoContent) =>
            new(true, statusCode, null, null);

        public static FamilyLinkOperationResult Failure(int statusCode, string errorMessage) =>
            new(false, statusCode, errorMessage, null);
    }

    internal sealed class FamilyLinkService : IFamilyLinkService
    {
        private static readonly HashSet<string> AllowedFamilyRelationships = new(StringComparer.OrdinalIgnoreCase)
        {
            "parent",
            "child",
            "spouse",
            "sibling",
            "guardian"
        };

        private readonly IdentityDbContext _db; 
        private readonly TimeProvider _timeProvider;

        public FamilyLinkService(IdentityDbContext db, TimeProvider? timeProvider = null)
        {
            _db = db;
            _timeProvider = timeProvider ?? TimeProvider.System;
        }

        public async Task<FamilyLinkOperationResult> AddFamilyLinkAsync(
            Guid userId,
            AddFamilyLinkRequest request,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var normalizedRelationship = NormalizeRelationship(request.RelationshipCode);
            if (string.IsNullOrWhiteSpace(normalizedRelationship))
            {
                return FamilyLinkOperationResult.Failure(StatusCodes.Status400BadRequest, "Relationship code is required.");
            }

            if (string.Equals(normalizedRelationship, "self", StringComparison.OrdinalIgnoreCase))
            {
                return FamilyLinkOperationResult.Failure(
                    StatusCodes.Status400BadRequest,
                    "Cannot add a 'self' link through family-links.");
            }

            if (!AllowedFamilyRelationships.Contains(normalizedRelationship))
            {
                return FamilyLinkOperationResult.Failure(
                    StatusCodes.Status400BadRequest,
                    $"Unsupported family relationship code '{request.RelationshipCode}'.");
            }

            var selfLink = await _db.UserPersonLinks
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.UserId == userId && x.RelationshipCode == "self" && x.ValidTo == null,
                    ct);

            if (selfLink is null)
            {
                return FamilyLinkOperationResult.Failure(
                    StatusCodes.Status400BadRequest,
                    "Active 'self' profile link is required before adding family links.");
            }

            var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
            var accessLevel = ParseAccessLevel(request.AccessLevel);

            Person targetPerson;

            if (request.PersonId.HasValue)
            {
                if (request.PersonId.Value == selfLink.PersonId)
                {
                    return FamilyLinkOperationResult.Failure(
                        StatusCodes.Status400BadRequest,
                        "Cannot link your own 'self' person profile as a family member.");
                }

                var existingPerson = await _db.Persons
                    .Include(p => p.Names)
                    .FirstOrDefaultAsync(p => p.Id == request.PersonId.Value, ct);

                if (existingPerson is null)
                {
                    return FamilyLinkOperationResult.Failure(
                        StatusCodes.Status404NotFound,
                        "Target person record was not found.");
                }

                targetPerson = existingPerson;
            }
            else
            {
                var validationError = ValidateInlineDependentInput(request);
                if (validationError is not null)
                {
                    return FamilyLinkOperationResult.Failure(StatusCodes.Status400BadRequest, validationError);
                }
                if (request.Identifier is not null && !string.IsNullOrWhiteSpace(request.Identifier.Value))
                {
                    var identifierTypeCode = request.Identifier.IdentifierTypeCode?.Trim();
                    if (string.IsNullOrWhiteSpace(identifierTypeCode))
                    {
                        return FamilyLinkOperationResult.Failure(
                            StatusCodes.Status400BadRequest,
                            "Identifier type code is required when providing an identifier.");
                    }
                    var normalizedValue = NormalizeIdentifierValue(request.Identifier.Value);

                    var duplicateIdentifier = await _db.PersonIdentifiers
                        .AnyAsync(
                            i => i.IdentifierTypeCode == identifierTypeCode && i.Value == normalizedValue,
                            ct);

                    if (duplicateIdentifier)
                    {
                        return FamilyLinkOperationResult.Failure(
                            StatusCodes.Status409Conflict,
                            "A person with this identifier already exists.");
                    }
                }

                targetPerson = BuildDependentPerson(request);
                _db.Persons.Add(targetPerson);
            }

            var hasActiveLink = await _db.UserPersonLinks
                .AnyAsync(
                    x => x.UserId == userId
                      && x.PersonId == targetPerson.Id
                      && x.ValidTo == null,
                    ct);

            if (hasActiveLink)
            {
                return FamilyLinkOperationResult.Failure(
                    StatusCodes.Status409Conflict,
                    "An active link to this person already exists.");
            }

            var newLink = new UserPersonLink
            {
                UserId = userId,
                PersonId = targetPerson.Id,
                RelationshipCode = normalizedRelationship,
                AccessLevel = accessLevel,
                ValidFrom = today,
                ValidTo = null,
                GrantedBy = userId
            };

            _db.UserPersonLinks.Add(newLink);

            try
            {
                await _db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex) when (IsUniqueViolation(ex))
            {
                return FamilyLinkOperationResult.Failure(
                    StatusCodes.Status409Conflict,
                    "A conflicting active link already exists.");
            }
            var names = targetPerson.Names
                .Select(n => new PersonNameDto(
                    n.Locale.ToString(),
                    BuildFullName(n.GivenName, n.MiddleName, n.FamilyName),
                    n.GivenName,
                    n.MiddleName,
                    n.FamilyName))
                .ToList();

            return FamilyLinkOperationResult.Success(MapToResponse(newLink, names));
        }

        public async Task<FamilyLinkOperationResult> EndFamilyLinkAsync(
            Guid userId,
            Guid linkId,
            CancellationToken ct = default)
        {
            var link = await _db.UserPersonLinks
                .FirstOrDefaultAsync(x => x.Id == linkId && x.UserId == userId, ct);

            if (link is null)
            {
                return FamilyLinkOperationResult.Failure(StatusCodes.Status404NotFound, "Family link not found.");
            }

            if (string.Equals(link.RelationshipCode, "self", StringComparison.OrdinalIgnoreCase))
            {
                return FamilyLinkOperationResult.Failure(
                    StatusCodes.Status400BadRequest,
                    "Cannot end a 'self' link.");
            }

            if (link.ValidTo is not null)
            {
                return FamilyLinkOperationResult.Failure(StatusCodes.Status409Conflict, "Family link is already ended.");
            }

            link.ValidTo = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);

            try
            {
                await _db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex) when (IsUniqueViolation(ex))
            {
                return FamilyLinkOperationResult.Failure(
                    StatusCodes.Status409Conflict,
                    "Unable to update family link due to a conflict.");
            }

            return FamilyLinkOperationResult.Ended();
        }

        private static string NormalizeRelationship(string? code) =>
            string.IsNullOrWhiteSpace(code) ? string.Empty : code.Trim().ToLowerInvariant();

        private static PersonAccessLevel ParseAccessLevel(string? rawLevel)
        {
            if (!string.IsNullOrWhiteSpace(rawLevel) &&
                Enum.TryParse<PersonAccessLevel>(rawLevel.Trim(), ignoreCase: true, out var parsed))
            {
                return parsed;
            }

            return PersonAccessLevel.View;
        }

        private static string? ValidateInlineDependentInput(AddFamilyLinkRequest request)
        {
            if (request.Names is null || request.Names.Count == 0)
            {
                return "Either PersonId or at least one localized name in Names is required.";
            }

            var seenLocales = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var name in request.Names)
            {
                if (string.IsNullOrWhiteSpace(name.Locale)
                    || string.IsNullOrWhiteSpace(name.GivenName)
                    || string.IsNullOrWhiteSpace(name.FamilyName))
                {
                    return "Each name entry requires Locale, GivenName, and FamilyName.";
                }

                if (!seenLocales.Add(name.Locale.Trim().ToLowerInvariant()))
                {
                    return $"Duplicate locale '{name.Locale}' is not allowed.";
                }
            }

            return null;
        }

        private static Person BuildDependentPerson(AddFamilyLinkRequest request)
        {
            var names = request.Names!.Select(n => new PersonName
            {
                Locale = ParseLocale(n.Locale),
                GivenName = n.GivenName?.Trim() ?? string.Empty,
                MiddleName = string.IsNullOrWhiteSpace(n.MiddleName) ? null : n.MiddleName.Trim(),
                FamilyName = n.FamilyName?.Trim() ?? string.Empty
            }).ToList();

            var person = new Person
            {
                Names = names
            };

            if (request.Identifier is not null && !string.IsNullOrWhiteSpace(request.Identifier.Value))
            {
                var identifierTypeCode = request.Identifier.IdentifierTypeCode!.Trim();

                person.Identifiers.Add(new PersonIdentifier
                {
                    IdentifierTypeCode = identifierTypeCode,
                    IssuingCountryCode = string.IsNullOrWhiteSpace(request.Identifier.IssuingCountryCode)
                        ? string.Empty
                        : request.Identifier.IssuingCountryCode.Trim().ToUpperInvariant(),
                    Value = NormalizeIdentifierValue(request.Identifier.Value)
                });
            }

            return person;
        }

        private static string BuildFullName(string givenName, string? middleName, string familyName) =>
    string.Join(
        " ",
        new[] { givenName, middleName, familyName }
            .Where(part => !string.IsNullOrWhiteSpace(part))
            .Select(part => part!.Trim()));

        private static Locale ParseLocale(string? rawLocale)
        {
            if (!string.IsNullOrWhiteSpace(rawLocale) &&
                Enum.TryParse<Locale>(rawLocale.Trim(), ignoreCase: true, out var parsed))
            {
                return parsed;
            }

            return default;
        }

        private static string NormalizeIdentifierValue(string value) =>
            new string(value
                .Trim()
                .ToUpperInvariant()
                .Where(char.IsLetterOrDigit)
                .ToArray());

        private static bool IsUniqueViolation(DbUpdateException ex) =>
            ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
            || ex.GetBaseException() is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };

        private static FamilyLinkResponse MapToResponse(UserPersonLink link, IReadOnlyList<PersonNameDto> names) =>
            new()
            {
                LinkId = link.Id,
                UserId = link.UserId,
                PersonId = link.PersonId,
                RelationshipCode = link.RelationshipCode,
                AccessLevel = link.AccessLevel.ToString(),
                ValidFrom = link.ValidFrom,
                ValidTo = link.ValidTo,
                GrantedBy = link.GrantedBy,
                Names = names
            };
    }
}
