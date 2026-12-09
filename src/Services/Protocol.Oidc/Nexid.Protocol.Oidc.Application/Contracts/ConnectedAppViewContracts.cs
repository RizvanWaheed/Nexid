namespace Nexid.Protocol.Oidc.Application.Contracts;

/// <param name="ThirdParty">The application asks for consent (it is not one of the organisation's own applications).</param>
public sealed record ConnectedAppViewContracts(string Id, string ClientId, string Application, string? LogoUrl, IReadOnlyList<string> Scopes,
    DateTimeOffset? GrantedAt, bool ThirdParty);
