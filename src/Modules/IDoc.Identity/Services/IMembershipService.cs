using IDoc.BuildingBlocks.Domain;
using IDoc.Contracts.Memberships;
using IDoc.Contracts.Organizations;
using IDoc.Identity.Domain.Access;
using IDoc.Identity.Domain.Organizations;
using IDoc.Identity.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;



namespace IDoc.Identity.Services
{
    public interface IMembershipService
    {
        Task<ServiceResult<MembershipResponse>> CreateAsync(
            CreateMembershipRequest request,
            Guid? actorId,
            CancellationToken cancellationToken = default);
    }

    internal sealed class MembershipService(IdentityDbContext dbContext) : IMembershipService
    {
        public async Task<ServiceResult<MembershipResponse>> CreateAsync(
            CreateMembershipRequest request,
            Guid? actorId,
            CancellationToken cancellationToken = default)
        {
            var organization = await dbContext.Set<Organization>()
                .FirstOrDefaultAsync(o => o.Id == request.OrganizationId, cancellationToken);

            if (organization is null)
            {
                return ServiceResult<MembershipResponse>.NotFound("Organization not found.");
            }

            var role = await dbContext.Set<Role>()
                .FirstOrDefaultAsync(r => r.Id == request.RoleId, cancellationToken);

            if (role is null)
            {
                return ServiceResult<MembershipResponse>.NotFound("Role not found.");
            }

            var roleOrgTypeCode = role.OrganizationTypeCode;
            var orgTypeCode = organization.TypeCode;

            // Reject roles whose OrganizationTypeCode does not match the target organization TypeCode
            if (string.IsNullOrWhiteSpace(roleOrgTypeCode) ||
                !string.Equals(roleOrgTypeCode, orgTypeCode, StringComparison.OrdinalIgnoreCase))
            {
                return ServiceResult<MembershipResponse>.BadRequest(
                    $"Role '{role.Code}' (OrganizationTypeCode: '{roleOrgTypeCode ?? "null"}') does not match organization type '{orgTypeCode}'.");
            }

            var alreadyExists = await dbContext.Set<Membership>()
                .AnyAsync(
                    m => m.OrganizationId == request.OrganizationId && m.UserId == request.UserId,
                    cancellationToken);

            if (alreadyExists)
            {
                return ServiceResult<MembershipResponse>.BadRequest(
                    "User is already a member of this organization.");
            }

            var startedOn = request.StartedOn ?? DateOnly.FromDateTime(DateTime.UtcNow);

            if (request.EndedOn.HasValue && request.EndedOn.Value < startedOn)
            {
                return ServiceResult<MembershipResponse>.BadRequest(
                    "EndedOn cannot be earlier than StartedOn.");
            }

            var strategy = dbContext.Database.CreateExecutionStrategy();

            Membership membership = null!;
            MembershipRole membershipRole = null!;

            try
            {
                await strategy.ExecuteAsync(async () =>
                {
                    await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

                    membership = new Membership
                    {
                        UserId = request.UserId,
                        OrganizationId = request.OrganizationId,
                        Status = MembershipStatus.Active,
                        StartedOn = startedOn,
                        EndedOn = request.EndedOn
                    };

                    dbContext.Set<Membership>().Add(membership);
                    await dbContext.SaveChangesAsync(cancellationToken);

                    membershipRole = new MembershipRole
                    {
                        MembershipId = membership.Id,
                        RoleId = role.Id
                    };

                    dbContext.Set<MembershipRole>().Add(membershipRole);
                    await dbContext.SaveChangesAsync(cancellationToken);

                    await transaction.CommitAsync(cancellationToken);
                });
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                return ServiceResult<MembershipResponse>.BadRequest(
                    "User is already a member of this organization.");
            }

            var response = new MembershipResponse(
                membership.Id,
                membership.OrganizationId,
                membership.UserId,
                membership.Status.ToString().ToLowerInvariant(),
                membership.StartedOn,
                membership.EndedOn,
                role.Code,
                [membershipRole.RoleId],
                membership.CreatedAt,
                membership.UpdatedAt);

            return ServiceResult<MembershipResponse>.Created(response);
        }
    }
}