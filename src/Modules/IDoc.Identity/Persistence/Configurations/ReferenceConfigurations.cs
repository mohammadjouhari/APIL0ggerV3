using IDoc.Identity.Domain.Reference;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IDoc.Identity.Persistence.Configurations;



internal sealed class CountryConfiguration : IEntityTypeConfiguration<Country>
{
    // ISO 3166-1 alpha-2.
    private const string IsoCodes =
        "AD AE AF AG AI AL AM AO AQ AR AS AT AU AW AX AZ " +
        "BA BB BD BE BF BG BH BI BJ BL BM BN BO BQ BR BS BT BV BW BY BZ " +
        "CA CC CD CF CG CH CI CK CL CM CN CO CR CU CV CW CX CY CZ " +
        "DE DJ DK DM DO DZ " +
        "EC EE EG EH ER ES ET " +
        "FI FJ FK FM FO FR " +
        "GA GB GD GE GF GG GH GI GL GM GN GP GQ GR GS GT GU GW GY " +
        "HK HM HN HR HT HU " +
        "ID IE IL IM IN IO IQ IR IS IT " +
        "JE JM JO JP " +
        "KE KG KH KI KM KN KP KR KW KY KZ " +
        "LA LB LC LI LK LR LS LT LU LV LY " +
        "MA MC MD ME MF MG MH MK ML MM MN MO MP MQ MR MS MT MU MV MW MX MY MZ " +
        "NA NC NE NF NG NI NL NO NP NR NU NZ " +
        "OM " +
        "PA PE PF PG PH PK PL PM PN PR PS PT PW PY " +
        "QA " +
        "RE RO RS RU RW " +
        "SA SB SC SD SE SG SH SI SJ SK SL SM SN SO SR SS ST SV SX SY SZ " +
        "TC TD TF TG TH TJ TK TL TM TN TO TR TT TV TW TZ " +
        "UA UG UM US UY UZ " +
        "VA VC VE VG VI VN VU " +
        "WF WS " +
        "YE YT " +
        "ZA ZM ZW";

    public void Configure(EntityTypeBuilder<Country> builder)
    {
        builder.ToTable("countries", table =>
            table.HasCheckConstraint("ck_countries_iso_code", "iso_code ~ '^[A-Z]{2}$'"));

        builder.HasKey(country => country.IsoCode);
        builder.Property(country => country.IsoCode).HasMaxLength(2).IsFixedLength();

        builder.HasData(IsoCodes
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(code => new Country { IsoCode = code }));
    }
}

internal sealed class IdentifierTypeConfiguration : IEntityTypeConfiguration<IdentifierType>
{
    public void Configure(EntityTypeBuilder<IdentifierType> builder)
    {
        builder.ToTable("identifier_types");
        builder.HasKey(type => type.Code);
        builder.Property(type => type.Code).HasMaxLength(50);

        builder.HasData(
            new IdentifierType { Code = IdentifierType.NationalId },
            new IdentifierType { Code = IdentifierType.Iqama },
            new IdentifierType { Code = IdentifierType.Passport });
    }
}

internal sealed class RelationshipTypeConfiguration : IEntityTypeConfiguration<RelationshipType>
{
    public void Configure(EntityTypeBuilder<RelationshipType> builder)
    {
        builder.ToTable("relationship_types");
        builder.HasKey(type => type.Code);
        builder.Property(type => type.Code).HasMaxLength(50);

        builder.HasData(
            new RelationshipType { Code = RelationshipType.Self },
            new RelationshipType { Code = RelationshipType.Parent },
            new RelationshipType { Code = RelationshipType.Child },
            new RelationshipType { Code = RelationshipType.Spouse },
            new RelationshipType { Code = RelationshipType.Guardian },
            new RelationshipType { Code = RelationshipType.Other });
    }
}

internal sealed class OrganizationTypeConfiguration : IEntityTypeConfiguration<OrganizationType>
{
    public void Configure(EntityTypeBuilder<OrganizationType> builder)
    {
        builder.ToTable("organization_types");
        builder.HasKey(type => type.Code);
        builder.Property(type => type.Code).HasMaxLength(50);

        builder.HasData(
            new OrganizationType { Code = OrganizationType.Platform },
            new OrganizationType { Code = OrganizationType.Provider },
            new OrganizationType { Code = OrganizationType.Pharmacy },
            new OrganizationType { Code = OrganizationType.Laboratory });
    }
}
