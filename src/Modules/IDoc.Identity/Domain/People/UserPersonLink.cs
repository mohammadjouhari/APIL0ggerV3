using IDoc.BuildingBlocks.Domain;

namespace IDoc.Identity.Domain.People;

/// <summary>
/// Lets a user act for a person: themselves (<c>self</c>) or a family member.
/// A link is ended with <see cref="ValidTo"/> rather than deleted.
/// </summary>
/// 

internal sealed class UserPersonLink : AuditableEntity
{
    public Guid UserId { get; set; }
    public Guid PersonId { get; set; }
    public string RelationshipCode { get; set; } = null!;
    public PersonAccessLevel AccessLevel { get; set; } = PersonAccessLevel.Full;
    public DateOnly ValidFrom { get; set; }
    public DateOnly? ValidTo { get; set; }
    public Guid? GrantedBy { get; set; }
}

internal enum PersonAccessLevel
{
    Full,
    View,
}
