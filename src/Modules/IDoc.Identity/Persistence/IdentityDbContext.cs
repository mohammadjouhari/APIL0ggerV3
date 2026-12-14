using IDoc.BuildingBlocks.Persistence;
using IDoc.BuildingBlocks.Persistence.Outbox;
using IDoc.Identity.Domain.Access;
using IDoc.Identity.Domain.Accounts;
using IDoc.Identity.Domain.Compliance;
using IDoc.Identity.Domain.Organizations;
using IDoc.Identity.Domain.People;
using IDoc.Identity.Domain.Reference;
using Microsoft.EntityFrameworkCore;

namespace IDoc.Identity.Persistence;


internal sealed class IdentityDbContext(DbContextOptions<IdentityDbContext> options) : DbContext(options)
{

    public const string Schema = "identity";

    public DbSet<User> Users => Set<User>();
    public DbSet<UserContact> UserContacts => Set<UserContact>();
    public DbSet<PasswordCredential> PasswordCredentials => Set<PasswordCredential>();
    public DbSet<ExternalLogin> ExternalLogins => Set<ExternalLogin>();
    public DbSet<MfaFactor> MfaFactors => Set<MfaFactor>();
    public DbSet<VerificationCode> VerificationCodes => Set<VerificationCode>();
    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<Person> Persons => Set<Person>();
    public DbSet<PersonIdentifier> PersonIdentifiers => Set<PersonIdentifier>();
    public DbSet<UserPersonLink> UserPersonLinks => Set<UserPersonLink>();

    public DbSet<Organization> Organizations => Set<Organization>();

    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<Membership> Memberships => Set<Membership>();
    public DbSet<PlatformRoleAssignment> PlatformRoleAssignments => Set<PlatformRoleAssignment>();

    public DbSet<Country> Countries => Set<Country>();
    public DbSet<IdentifierType> IdentifierTypes => Set<IdentifierType>();
    public DbSet<RelationshipType> RelationshipTypes => Set<RelationshipType>();
    public DbSet<OrganizationType> OrganizationTypes => Set<OrganizationType>();

    public DbSet<LegalDocument> LegalDocuments => Set<LegalDocument>();
    public DbSet<UserConsent> UserConsents => Set<UserConsent>();
    public DbSet<SecurityEvent> SecurityEvents => Set<SecurityEvent>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.HasPostgresExtension("citext");

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(IdentityDbContext).Assembly);
        modelBuilder.Entity<SecurityEvent>(entity =>
        {
            entity.Property(e => e.Type).HasConversion<int>();
        });
        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
        modelBuilder.ApplyAuditableConventions();
    }
}
