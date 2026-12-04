namespace Nexid.Protocol.Saml.Application.Contracts;

public sealed record SamlAssertionResultContracts(string Issuer, string AssertionId, DateTimeOffset NotOnOrAfter, string NameId, string? NameIdFormat, string? SessionIndex,
    IReadOnlyDictionary<string, IReadOnlyList<string>> Attributes, IReadOnlyList<string> AuthnContexts);
