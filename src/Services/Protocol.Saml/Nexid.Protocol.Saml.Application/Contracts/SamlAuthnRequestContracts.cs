namespace Nexid.Protocol.Saml.Application.Contracts;

public sealed record SamlAuthnRequestContracts(string Id, string Issuer, DateTimeOffset? IssueInstant, string? Destination, string? AcsUrl, int? AcsIndex,
    string? ProtocolBinding, string? NameIdFormat, bool ForceAuthn, bool IsPassive, IReadOnlyList<string> RequestedAuthnContexts, bool HasSignature);
