using IDoc.BuildingBlocks.Domain;
using IDoc.BuildingBlocks.Persistence;
using IDoc.Identity.Domain.Organizations;
using IDoc.Identity.Domain.Reference;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IDoc.Identity.Persistence.Configurations;




internal sealed class OrganizationConfiguration : IEntityTypeConfiguration<Organization>
{
    public void Configure(EntityTypeBuilder<Organization> builder)
    {
        builder.ToTable("organizations", table =>
        {
            table.HasEnumCheck<Organization, OrganizationStatus>("status");
            table.HasCheckConstraint("ck_organizations_not_own_parent", "parent_id IS NULL OR parent_id <> id");
        });

        builder.Property(organization => organization.TypeCode).HasMaxLength(50);
        builder.Property(organization => organization.Status).HasSnakeCaseEnum();

        builder.HasOne<OrganizationType>()
            .WithMany()
            .HasForeignKey(organization => organization.TypeCode)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Organization>()
            .WithMany()
            .HasForeignKey(organization => organization.ParentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(organization => organization.Names)
            .WithOne()
            .HasForeignKey(name => name.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(organization => organization.Identifiers)
            .WithOne()
            .HasForeignKey(identifier => identifier.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class OrganizationNameConfiguration : IEntityTypeConfiguration<OrganizationName>
{
    public void Configure(EntityTypeBuilder<OrganizationName> builder)
    {
        builder.ToTable("organization_names", table => table.HasEnumCheck<OrganizationName, Locale>("locale"));

        builder.HasKey(name => new { name.OrganizationId, name.Locale });
        builder.Property(name => name.Locale).HasSnakeCaseEnum();
        builder.Property(name => name.Name).HasMaxLength(200);
    }
}

internal sealed class OrganizationIdentifierConfiguration : IEntityTypeConfiguration<OrganizationIdentifier>
{
    public void Configure(EntityTypeBuilder<OrganizationIdentifier> builder)
    {
        builder.ToTable("organization_identifiers", table =>
            table.HasEnumCheck<OrganizationIdentifier, OrganizationIdentifierType>("type"));

        builder.Property(identifier => identifier.Type).HasSnakeCaseEnum();
        builder.Property(identifier => identifier.Value).HasMaxLength(100);

        builder.HasIndex(identifier => new { identifier.Type, identifier.Value }).IsUnique();
        builder.HasIndex(identifier => new { identifier.OrganizationId, identifier.Type }).IsUnique();
    }
}
