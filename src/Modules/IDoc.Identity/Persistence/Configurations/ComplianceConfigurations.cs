using IDoc.BuildingBlocks.Domain;
using IDoc.BuildingBlocks.Persistence;
using IDoc.Identity.Domain.Accounts;
using IDoc.Identity.Domain.Compliance;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IDoc.Identity.Persistence.Configurations;



internal sealed class LegalDocumentConfiguration : IEntityTypeConfiguration<LegalDocument>
{
    public void Configure(EntityTypeBuilder<LegalDocument> builder)
    {
        builder.ToTable("legal_documents", table =>
        {
            table.HasEnumCheck<LegalDocument, LegalDocumentType>("type");
            table.HasEnumCheck<LegalDocument, Locale>("locale");
        });

        builder.Property(document => document.Type).HasSnakeCaseEnum();
        builder.Property(document => document.Locale).HasSnakeCaseEnum();
        builder.Property(document => document.Version).HasMaxLength(20);
        builder.Property(document => document.ContentUrl).HasMaxLength(500);

        builder.HasIndex(document => new { document.Type, document.Locale, document.Version }).IsUnique();
    }
}

internal sealed class UserConsentConfiguration : IEntityTypeConfiguration<UserConsent>
{
    public void Configure(EntityTypeBuilder<UserConsent> builder)
    {
        builder.ToTable("user_consents");
        builder.HasKey(consent => new { consent.UserId, consent.LegalDocumentId });

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(consent => consent.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<LegalDocument>()
            .WithMany()
            .HasForeignKey(consent => consent.LegalDocumentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class SecurityEventConfiguration : IEntityTypeConfiguration<SecurityEvent>
{
    public void Configure(EntityTypeBuilder<SecurityEvent> builder)
    {
        // No foreign keys: the log keeps failed logins for unknown accounts and outlives deleted users.
        builder.ToTable("security_events", table => table.HasEnumCheck<SecurityEvent, SecurityEventType>("type"));

        builder.Property(securityEvent => securityEvent.Id).UseIdentityAlwaysColumn();
        builder.Property(securityEvent => securityEvent.Type).HasSnakeCaseEnum();
        builder.Property(securityEvent => securityEvent.UserAgent).HasMaxLength(500);
        builder.Property(securityEvent => securityEvent.Metadata).HasColumnType("jsonb");

        builder.HasIndex(securityEvent => new { securityEvent.UserId, securityEvent.OccurredAt });
        builder.HasIndex(securityEvent => securityEvent.OccurredAt);
    }
}
