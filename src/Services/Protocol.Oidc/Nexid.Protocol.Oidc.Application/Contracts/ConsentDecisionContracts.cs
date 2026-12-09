namespace Nexid.Protocol.Oidc.Application.Contracts;

public sealed record ConsentDecisionContracts(string ClientId, IReadOnlyList<string> Scopes, bool Allow);
