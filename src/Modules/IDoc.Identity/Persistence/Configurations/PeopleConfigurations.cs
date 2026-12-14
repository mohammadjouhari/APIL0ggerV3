using IDoc.BuildingBlocks.Domain;
using IDoc.BuildingBlocks.Persistence;
using IDoc.Identity.Domain.Accounts;
using IDoc.Identity.Domain.People;
using IDoc.Identity.Domain.Reference;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IDoc.Identity.Persistence.Configurations;



internal sealed class PersonConfiguration : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> builder)
    {
        builder.ToTable("persons", table => table.HasEnumCheck<Person, Sex>("sex"));

        builder.Property(person => person.Sex).HasSnakeCaseEnum();

        builder.HasMany(person => person.Names)
            .WithOne()
            .HasForeignKey(name => name.PersonId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(person => person.Identifiers)
            .WithOne()
            .HasForeignKey(identifier => identifier.PersonId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class PersonNameConfiguration : IEntityTypeConfiguration<PersonName>
{
    public void Configure(EntityTypeBuilder<PersonName> builder)
    {
        builder.ToTable("person_names", table => table.HasEnumCheck<PersonName, Locale>("locale"));

        builder.HasKey(name => new { name.PersonId, name.Locale });
        builder.Property(name => name.Locale).HasSnakeCaseEnum();
        builder.Property(name => name.GivenName).HasMaxLength(100);
        builder.Property(name => name.MiddleName).HasMaxLength(100);
        builder.Property(name => name.FamilyName).HasMaxLength(100);
    }
}

internal sealed class PersonIdentifierConfiguration : IEntityTypeConfiguration<PersonIdentifier>
{
    public void Configure(EntityTypeBuilder<PersonIdentifier> builder)
    {
        builder.ToTable("person_identifiers");

        builder.Property(identifier => identifier.IdentifierTypeCode).HasMaxLength(50);
        builder.Property(identifier => identifier.IssuingCountryCode).HasMaxLength(2).IsFixedLength();
        builder.Property(identifier => identifier.Value).HasMaxLength(50);

        builder.HasOne<IdentifierType>()
            .WithMany()
            .HasForeignKey(identifier => identifier.IdentifierTypeCode)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Country>()
            .WithMany()
            .HasForeignKey(identifier => identifier.IssuingCountryCode)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(identifier => new
            {
                identifier.IdentifierTypeCode,
                identifier.IssuingCountryCode,
                identifier.Value,
            })
            .IsUnique()
            .HasDatabaseName("ux_person_identifiers_value");

        builder.HasIndex(identifier => new
            {
                identifier.PersonId,
                identifier.IdentifierTypeCode,
                identifier.IssuingCountryCode,
            })
            .IsUnique()
            .HasDatabaseName("ux_person_identifiers_one_per_type");
    }
}

internal sealed class UserPersonLinkConfiguration : IEntityTypeConfiguration<UserPersonLink>
{
    private const string ActiveSelf = $"relationship_code = '{RelationshipType.Self}' AND valid_to IS NULL";

    public void Configure(EntityTypeBuilder<UserPersonLink> builder)
    {
        builder.ToTable("user_person_links", table =>
        {
            table.HasEnumCheck<UserPersonLink, PersonAccessLevel>("access_level");
            table.HasCheckConstraint("ck_user_person_links_period", "valid_to IS NULL OR valid_to >= valid_from");
        });

        builder.Property(link => link.RelationshipCode).HasMaxLength(50);
        builder.Property(link => link.AccessLevel).HasSnakeCaseEnum();

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(link => link.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Person>()
            .WithMany()
            .HasForeignKey(link => link.PersonId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<RelationshipType>()
            .WithMany()
            .HasForeignKey(link => link.RelationshipCode)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(link => link.GrantedBy)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(link => link.UserId)
            .IsUnique()
            .HasFilter(ActiveSelf)
            .HasDatabaseName("ux_user_person_links_one_self_per_user");

        builder.HasIndex(link => link.PersonId)
            .IsUnique()
            .HasFilter(ActiveSelf)
            .HasDatabaseName("ux_user_person_links_one_self_per_person");

        builder.HasIndex(link => new { link.UserId, link.PersonId })
            .IsUnique()
            .HasFilter("valid_to IS NULL")
            .HasDatabaseName("ux_user_person_links_one_active_link");
    }
}
