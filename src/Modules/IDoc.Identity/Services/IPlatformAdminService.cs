using IDoc.Contracts.Organizations;
using IDoc.Contracts.PlatformAdmins;
using IDoc.Identity.Domain.Access;
using IDoc.Identity.Domain.Accounts;
using IDoc.Identity.Domain.Compliance;
using IDoc.Identity.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Net;


using System.Text.Json;
namespace IDoc.Identity.Services
{
    public interface IPlatformAdminService
    {
        Task<ServiceResult<PlatformAdminResponse>> GrantAsync(
            Guid targetUserId,
            Guid? actorId,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<bool>> RevokeAsync(
            Guid targetUserId,
            Guid? actorId,
            CancellationToken cancellationToken = default);
    }
    internal sealed class PlatformAdminService(IdentityDbContext dbContext) : IPlatformAdminService
    {
        public async Task<ServiceResult<PlatformAdminResponse>> GrantAsync(
            Guid targetUserId,
            Guid? actorId,
            CancellationToken cancellationToken = default)
        {
            var userExists = await dbContext.Set<User>()
                .AnyAsync(u => u.Id == targetUserId, cancellationToken);

            if (!userExists)
            {
                return ServiceResult<PlatformAdminResponse>.NotFound("User not found.");
            }

            var platformAdminRole = await dbContext.Set<Role>()
                .FirstOrDefaultAsync(
                    r => r.Code == Role.PlatformAdmin && r.Scope == RoleScope.Platform,
                    cancellationToken);

            if (platformAdminRole is null)
            {
                return ServiceResult<PlatformAdminResponse>.NotFound("Platform admin role not found.");
            }

            var existingAssignment = await dbContext.Set<PlatformRoleAssignment>()
                .FirstOrDefaultAsync(
                    a => a.UserId == targetUserId && a.RoleId == platformAdminRole.Id,
                    cancellationToken);

            if (existingAssignment is not null)
            {
                return ServiceResult<PlatformAdminResponse>.BadRequest(
                    "User is already a platform admin.");
            }

            var strategy = dbContext.Database.CreateExecutionStrategy();
            PlatformRoleAssignment assignment = null!;

            try
            {
                await strategy.ExecuteAsync(async () =>
                {
                    await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

                    assignment = new PlatformRoleAssignment
                    {
                        UserId = targetUserId,
                        RoleId = platformAdminRole.Id,
                        GrantedAt = DateTimeOffset.UtcNow
                    };

                    dbContext.Set<PlatformRoleAssignment>().Add(assignment);
                    await dbContext.SaveChangesAsync(cancellationToken);

                    await transaction.CommitAsync(cancellationToken);
                });
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                return ServiceResult<PlatformAdminResponse>.BadRequest(
                    "User is already a platform admin.");
            }
            await dbContext.SecurityEvents.AddAsync(new SecurityEvent
            {
                Type = SecurityEventType.RoleGranted,
                UserId = targetUserId,
                ActorUserId = actorId,
                OccurredAt = DateTimeOffset.UtcNow,
            });
            await dbContext.SaveChangesAsync(cancellationToken);

            return ServiceResult<PlatformAdminResponse>.Created(
                new PlatformAdminResponse(
                    assignment.UserId,
                    platformAdminRole.Code,
                    assignment.GrantedAt));
        }

        public async Task<ServiceResult<bool>> RevokeAsync(
       Guid targetUserId,
       Guid? actorId,
       CancellationToken cancellationToken = default)
        {
            if (actorId.HasValue && actorId.Value == targetUserId)
            {
                return ServiceResult<bool>.BadRequest("You cannot revoke your own platform admin role.");
            }

            var userExists = await dbContext.Set<User>()
                .AnyAsync(u => u.Id == targetUserId, cancellationToken);

            if (!userExists)
            {
                return ServiceResult<bool>.NotFound("User not found.");
            }

            var platformAdminRole = await dbContext.Set<Role>()
                .FirstOrDefaultAsync(
                    r => r.Code == Role.PlatformAdmin && r.Scope == RoleScope.Platform,
                    cancellationToken);

            if (platformAdminRole is null)
            {
                return ServiceResult<bool>.NotFound("Platform admin role not found.");
            }

            var assignment = await dbContext.Set<PlatformRoleAssignment>()
                .FirstOrDefaultAsync(
                    a => a.UserId == targetUserId && a.RoleId == platformAdminRole.Id,
                    cancellationToken);

            if (assignment is null)
            {
                return ServiceResult<bool>.NotFound("User is not a platform admin.");
            }

            var strategy = dbContext.Database.CreateExecutionStrategy();

            await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

                dbContext.Set<PlatformRoleAssignment>().Remove(assignment);
                await dbContext.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);
            });
            await dbContext.SecurityEvents.AddAsync(new SecurityEvent
            {
                Type = SecurityEventType.RoleRevoked,
                UserId = targetUserId,
                ActorUserId = actorId,
                OccurredAt = DateTimeOffset.UtcNow,
            });

            return ServiceResult<bool>.Ok(true); // Or NoContent(true) / Success(true) matching your ServiceResult<T> API
        }
    }
}
