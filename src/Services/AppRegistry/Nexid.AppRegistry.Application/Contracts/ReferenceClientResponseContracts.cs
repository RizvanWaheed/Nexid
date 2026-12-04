namespace Nexid.AppRegistry.Application.Contracts;

public sealed record ReferenceClientResponseContracts(string Tenant, string ClientId, string Authority, string RedirectUri, string PostLogoutRedirectUri, string Scopes);
