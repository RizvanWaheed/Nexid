namespace Nexid.Protocol.Saml.Application.Contracts;

/// <summary>LogoutRequest (NameId, SessionIndexes) or LogoutResponse (InResponseTo, Status).</summary>
public sealed record SamlLogoutMessageContracts(bool IsRequest, string Id, string Issuer, string? Destination, string? NameId, IReadOnlyList<string> SessionIndexes,
    string? InResponseTo, string? Status, bool HasSignature);
