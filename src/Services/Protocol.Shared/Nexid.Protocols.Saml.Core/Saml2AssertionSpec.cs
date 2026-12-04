namespace Nexid.Protocols.Saml.Core;

public sealed record Saml2AssertionSpec(
    string Id,
    string Issuer,
    DateTimeOffset IssueInstant,
    string NameId,
    string NameIdFormat,
    string? SpNameQualifier,
    string? Recipient,
    string? InResponseTo,
    DateTimeOffset NotBefore,
    DateTimeOffset NotOnOrAfter,
    string Audience,
    DateTimeOffset AuthnInstant,
    string? SessionIndex,
    string AuthnContextClassRef,
    IReadOnlyList<Saml2AttributeSpec> Attributes);
