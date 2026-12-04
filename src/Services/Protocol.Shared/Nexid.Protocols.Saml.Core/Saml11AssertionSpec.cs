namespace Nexid.Protocols.Saml.Core;

public sealed record Saml11AssertionSpec(string Id, string Issuer, DateTimeOffset IssueInstant, DateTimeOffset NotBefore, DateTimeOffset NotOnOrAfter,
    string Audience, string NameId, string? NameIdFormat, string AuthenticationMethod, DateTimeOffset AuthenticationInstant,
    IReadOnlyList<Saml11AttributeSpec> Attributes);
