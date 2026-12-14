using IDoc.BuildingBlocks.Domain;
using IDoc.Identity.Domain.Access;
using IDoc.Identity.Domain.Accounts;
using IDoc.Identity.Persistence;
using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using IDoc.Identity.Security;

namespace IDoc.Identity.Seeder

{
    internal static class LocalPlatformAdminSeeder
    {
        private const string AdminEmail = "admin@local.test";
        private const string PlainPassword = "P@ssw0rd";

        public static async Task SeedAsync(
            IdentityDbContext db,
            IPasswordHasher hasher,
            CancellationToken ct = default)
        {
            var now = DateTimeOffset.UtcNow;
            var normalizedEmail = AdminEmail.Trim().ToLowerInvariant();

            var platformAdminRole = await db.Roles
                .FirstOrDefaultAsync(r => r.Code == Role.PlatformAdmin, ct);

            if (platformAdminRole is null)
            {
                platformAdminRole = new Role
                {
                    Code = Role.PlatformAdmin,
                    Scope = RoleScope.Platform 
                };
                db.Roles.Add(platformAdminRole);
                await db.SaveChangesAsync(ct);
            }

            var existingUser = await db.Users
                .Include(u => u.Contacts)
                .Include(u => u.PasswordCredential)
                .FirstOrDefaultAsync(
                    u => u.Contacts.Any(c =>
                        c.Channel == ContactChannel.Email &&
                        c.Value == normalizedEmail),
                    ct);

            User targetUser;

            if (existingUser is not null)
            {
                targetUser = existingUser;
            }
            else
            {
                targetUser = new User
                {
                    Status = UserStatus.Active,
                    PreferredLocale = Locale.En,
                    FailedLoginCount = 0
                };

                targetUser.Contacts.Add(new UserContact
                {
                    Channel = ContactChannel.Email,
                    Value = normalizedEmail,
                    IsPrimary = true,
                    VerifiedAt = now
                });

                targetUser.PasswordCredential = new PasswordCredential
                {
                    PasswordHash = hasher.Hash(PlainPassword),
                    HashAlgorithm = hasher.HashAlgorithmName,
                    MustChange = false,
                    ChangedAt = now
                };

                db.Users.Add(targetUser);
                await db.SaveChangesAsync(ct);
            }

            var hasRoleAssignment = await db.PlatformRoleAssignments
                .AnyAsync(a => a.UserId == targetUser.Id && a.RoleId == platformAdminRole.Id, ct);

            if (!hasRoleAssignment)
            {
                db.PlatformRoleAssignments.Add(new PlatformRoleAssignment
                {
                    UserId = targetUser.Id,
                    RoleId = platformAdminRole.Id,
                    GrantedBy = null,
                    GrantedAt = now
                });

                await db.SaveChangesAsync(ct);
            }
        }
    }
}
