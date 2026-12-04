namespace Nexid.Protocol.Saml.Application.Contracts;

public sealed record SamlAssertionModelContracts(string NameId, string NameIdFormat, string Audience, string Recipient, DateTimeOffset AuthnInstant,
    string SessionIndex, string AuthnContextClassRef, IReadOnlyList<SamlAttributeModelContracts> Attributes, TimeSpan Lifetime);
