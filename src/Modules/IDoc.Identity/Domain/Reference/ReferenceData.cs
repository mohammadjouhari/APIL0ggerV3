namespace IDoc.Identity.Domain.Reference;

// Codes only. Display labels are translated by the clients.

internal sealed class Country
{
    /// <summary>ISO 3166-1 alpha-2, for example <c>SA</c>.</summary>
    public string IsoCode { get; set; } = null!;
}



internal sealed class IdentifierType
{
    public const string NationalId = "national_id";
    public const string Iqama = "iqama";
    public const string Passport = "passport";

    public string Code { get; set; } = null!;
}

internal sealed class RelationshipType
{
    public const string Self = "self";
    public const string Parent = "parent";
    public const string Child = "child";
    public const string Spouse = "spouse";
    public const string Guardian = "guardian";
    public const string Other = "other";

    public string Code { get; set; } = null!;
}

internal sealed class OrganizationType
{
    public const string Platform = "platform";
    public const string Provider = "provider";
    public const string Pharmacy = "pharmacy";
    public const string Laboratory = "laboratory";

    public string Code { get; set; } = null!;
}
