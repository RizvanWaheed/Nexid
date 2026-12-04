using Nexid.Auth.Security;
using Nexid.Protocol.OAuth.Application.Abstractions;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocols.OpenIddict;
using Nexid.Auth.SharedKernel;
using OpenIddict.Abstractions;
using Nexid.Common.SharedKernel;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Nexid.Protocol.OAuth.Infrastructure.Adapters;

public sealed class OpenIddictClientStoreAdapters(IOpenIddictApplicationManager manager) : IClientRegistrationStoreAbstractions
{
    public async Task<bool> ExistsAsync(string clientId, CancellationToken ct) => await manager.FindByClientIdAsync(clientId, ct) is not null;

    public async Task<(string StoreId, string? Secret)> CreateAsync(string clientId, string displayName, ApplicationKindDomain kind, OAuthSettingsInputContracts settings, CancellationToken ct)
    {
        var confidential = kind is ApplicationKindDomain.Web or ApplicationKindDomain.Machine;
        var secret = confidential ? SecretGeneratorSecurity.Generate(32) : null;
        var descriptor = new OpenIddictApplicationDescriptor
        {
            ClientId = clientId,
            ClientSecret = secret,
            ClientType = confidential ? ClientTypes.Confidential : ClientTypes.Public,
            ConsentType = ConsentTypes.Implicit,
            DisplayName = displayName,
        };
        Apply(descriptor, kind, settings);
        var created = await manager.CreateAsync(descriptor, ct);
        return ((await manager.GetIdAsync(created, ct))!, secret);
    }

    public async Task UpdateAsync(string storeId, string displayName, ApplicationKindDomain kind, OAuthSettingsInputContracts settings, CancellationToken ct)
    {
        var app = await LoadAsync(storeId, ct);
        var descriptor = new OpenIddictApplicationDescriptor();
        await manager.PopulateAsync(descriptor, app, ct);
        descriptor.DisplayName = displayName;
        descriptor.RedirectUris.Clear();
        descriptor.PostLogoutRedirectUris.Clear();
        descriptor.Permissions.Clear();
        descriptor.Requirements.Clear();
        Apply(descriptor, kind, settings);
        await manager.UpdateAsync(app, descriptor, ct);
    }

    public async Task<string> RotateSecretAsync(string storeId, CancellationToken ct)
    {
        var app = await LoadAsync(storeId, ct);
        var descriptor = new OpenIddictApplicationDescriptor();
        await manager.PopulateAsync(descriptor, app, ct);
        var secret = SecretGeneratorSecurity.Generate(32);
        descriptor.ClientSecret = secret;
        await manager.UpdateAsync(app, descriptor, ct);
        return secret;
    }

    public async Task<OAuthSettingsViewContracts> GetAsync(string storeId, string clientId, ApplicationKindDomain kind, CancellationToken ct)
    {
        var app = await LoadAsync(storeId, ct);
        var permissions = await manager.GetPermissionsAsync(app, ct);
        return new OAuthSettingsViewContracts(clientId, kind, await manager.GetClientTypeAsync(app, ct) ?? ClientTypes.Public,
            await manager.GetRedirectUrisAsync(app, ct), await manager.GetPostLogoutRedirectUrisAsync(app, ct),
            permissions.Contains(Permissions.GrantTypes.RefreshToken), permissions.Contains(Permissions.GrantTypes.DeviceCode),
            NexidScopes.ClientGrantable.Where(s => permissions.Contains(Permissions.Prefixes.Scope + s)).ToList());
    }

    public async Task DeleteAsync(string storeId, CancellationToken ct)
    {
        if (await manager.FindByIdAsync(storeId, ct) is { } app) await manager.DeleteAsync(app, ct);
    }

    private async Task<object> LoadAsync(string storeId, CancellationToken ct) =>
        await manager.FindByIdAsync(storeId, ct) ?? throw new NotFoundExceptionDomain("OAuth client");

    private static void Apply(OpenIddictApplicationDescriptor d, ApplicationKindDomain kind, OAuthSettingsInputContracts settings)
    {
        d.Permissions.UnionWith([Permissions.Endpoints.Token, Permissions.Endpoints.Revocation]);
        // Authorization services: explicit per client (audience nexid-authz through the scope store).
        foreach (var scope in (settings.AuthorizationScopes ?? []).Where(s => NexidScopes.ClientGrantable.Contains(s)).Distinct())
            d.Permissions.Add(Permissions.Prefixes.Scope + scope);
        if (kind == ApplicationKindDomain.Machine)
        {
            d.Permissions.UnionWith([Permissions.Endpoints.Introspection, Permissions.GrantTypes.ClientCredentials]);
            return;
        }

        d.Permissions.UnionWith(
        [
            Permissions.Endpoints.Authorization, Permissions.Endpoints.EndSession, Permissions.GrantTypes.AuthorizationCode, Permissions.ResponseTypes.Code,
            Permissions.Scopes.Email, Permissions.Scopes.Profile, Permissions.Scopes.Roles,
            Permissions.Prefixes.Scope + NexidScopes.Groups, Permissions.Prefixes.Scope + NexidScopes.Tenant,
        ]);
        if (settings.AllowRefreshTokens) d.Permissions.Add(Permissions.GrantTypes.RefreshToken);
        if (settings.AllowDeviceFlow) d.Permissions.UnionWith([Permissions.Endpoints.DeviceAuthorization, Permissions.GrantTypes.DeviceCode]);
        if (kind == ApplicationKindDomain.Web) d.Permissions.Add(Permissions.Endpoints.Introspection);
        d.Requirements.Add(Requirements.Features.ProofKeyForCodeExchange);
        foreach (var uri in settings.RedirectUris) d.RedirectUris.Add(new Uri(uri, UriKind.Absolute));
        foreach (var uri in settings.PostLogoutRedirectUris) d.PostLogoutRedirectUris.Add(new Uri(uri, UriKind.Absolute));
    }
}
