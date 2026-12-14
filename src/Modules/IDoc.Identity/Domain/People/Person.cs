using IDoc.BuildingBlocks.Domain;


namespace IDoc.Identity.Domain.People;

/// <summary>
/// A human: a patient, a family member, or a staff member. Other modules key their
/// records by <see cref="Entity.Id"/>, which never changes even when the person later gets their own login.
/// </summary>
/// 
internal sealed class Person : AuditableEntity
{
    public DateOnly? BirthDate { get; set; }
    public Sex? Sex { get; set; }
    public DateTimeOffset? DeceasedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public List<PersonName> Names { get; set; } = [];
    public List<PersonIdentifier> Identifiers { get; } = [];
}

internal enum Sex
{
    Male,
    Female,
}

internal sealed class PersonName
{
    public Guid PersonId { get; set; }
    public Locale Locale { get; set; }
    public string GivenName { get; set; } = null!;
    public string? MiddleName { get; set; }
    public string FamilyName { get; set; } = null!;
}

/// <summary>A national ID, iqama, or passport number, unique across all people.</summary>
internal sealed class PersonIdentifier : AuditableEntity
{
    public Guid PersonId { get; set; }
    public string IdentifierTypeCode { get; set; } = null!;
    public string IssuingCountryCode { get; set; } = null!;
    public string Value { get; set; } = null!;
    public DateTimeOffset? VerifiedAt { get; set; }
}
