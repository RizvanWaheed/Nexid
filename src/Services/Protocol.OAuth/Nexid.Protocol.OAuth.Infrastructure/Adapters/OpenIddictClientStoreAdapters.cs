using Nexid.Auth.Security;
using Nexid.Protocol.OAuth.Application.Abstractions;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocols.OpenIddict;
using Nexid.Auth.SharedKernel;
using System.Text.Json;
using Nexid.Protocols.OpenIddict.Audiences;
using OpenIddict.Abstractions;
using Nexid.Common.SharedKernel;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Nexid.Protocol.OAuth.Infrastructure.Adapters;

public sealed class OpenIddictClientStoreAdapters(IOpenIddictApplicationManager manager, IOpenIddictScopeManager scopes) : IClientRegistrationStoreAbstractions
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

    public async Task SetResourcesAsync(string storeId, IReadOnlyDictionary<string, IReadOnlyList<string>> resources, IReadOnlyDictionary<string, string> names,
        CancellationToken ct)
    {
        var app = await LoadAsync(storeId, ct);
        var descriptor = new OpenIddictApplicationDescriptor();
        await manager.PopulateAsync(descriptor, app, ct);

        // Scope permissions of API resources are Nexid's to manage: drop the previous ones, add the current ones.
        descriptor.Permissions.RemoveWhere(p => p.StartsWith(Permissions.Prefixes.Scope, StringComparison.Ordinal)
                                               && !NexidOwnScopes.Contains(p[Permissions.Prefixes.Scope.Length..]));
        // Nexid's own scopes (authz.*, biometrics.*) stay governed by the application's checkboxes: granting the built-in
        // Authorization or Biometrics API resource narrows tokens to it, it does not widen what the client may ask for.
        foreach (var scope in resources.Values.SelectMany(v => v).Where(s => !NexidOwnScopes.Contains(s)).Distinct(StringComparer.Ordinal))
            descriptor.Permissions.Add(Permissions.Prefixes.Scope + scope);

        if (resources.Count == 0)
        {
            descriptor.Settings.Remove(ResourceGrantAudiences.SettingKey);
            descriptor.Settings.Remove(ResourceGrantAudiences.NamesSettingKey);
        }
        else
        {
            descriptor.Settings[ResourceGrantAudiences.SettingKey] = ResourceGrantAudiences.Serialize(resources);
            descriptor.Settings[ResourceGrantAudiences.NamesSettingKey] = JsonSerializer.Serialize(names);
        }
        await manager.UpdateAsync(app, descriptor, ct);
    }

    public async Task EnsureScopesAsync(IEnumerable<string> names, CancellationToken ct)
    {
        foreach (var name in names.Distinct(StringComparer.Ordinal))
        {
            if (await scopes.FindByNameAsync(name, ct) is not null) continue;
            try
            {
                await scopes.CreateAsync(new OpenIddictScopeDescriptor { Name = name, DisplayName = name }, ct);
            }
            catch (Exception) when (!ct.IsCancellationRequested)
            {
                // Created meanwhile by another organisation or replica (scope names are shared, their meaning is per
                // resource): fine. Anything else surfaces.
                if (await scopes.FindByNameAsync(name, ct) is null) throw;
            }
        }
    }

    public async Task<bool> AuthenticateAsync(string clientId, string clientSecret, CancellationToken ct)
    {
        if (await manager.FindByClientIdAsync(clientId, ct) is not { } app) return false;
        if (!await manager.HasClientTypeAsync(app, ClientTypes.Confidential, ct)) return false;
        return await manager.ValidateClientSecretAsync(app, clientSecret, ct);
    }

    public async Task<(IReadOnlySet<string> Scopes, IReadOnlyDictionary<string, IReadOnlyList<string>> Resources)> PermittedAsync(string clientId, CancellationToken ct)
    {
        if (await manager.FindByClientIdAsync(clientId, ct) is not { } app)
            return (new HashSet<string>(), new Dictionary<string, IReadOnlyList<string>>());
        var permissions = await manager.GetPermissionsAsync(app, ct);
        var scopes = permissions.Where(p => p.StartsWith(Permissions.Prefixes.Scope, StringComparison.Ordinal))
            .Select(p => p[Permissions.Prefixes.Scope.Length..]).ToHashSet(StringComparer.Ordinal);
        scopes.Add(Scopes.OpenId);
        if (permissions.Contains(Permissions.GrantTypes.RefreshToken)) scopes.Add(Scopes.OfflineAccess);
        return (scopes, await ValidateResourceHandlerAudiences.PermittedAsync(manager, clientId, ct));
    }

    /// <summary>Scopes whose permissions <see cref="Apply"/> manages (OpenID Connect and Nexid's own APIs).</summary>
    private static readonly HashSet<string> NexidOwnScopes = new(
        [Scopes.OpenId, Scopes.Email, Scopes.Profile, Scopes.Roles, Scopes.Phone, Scopes.Address, Scopes.OfflineAccess, NexidScopes.Groups, NexidScopes.Tenant,
            .. NexidScopes.ClientGrantable], StringComparer.Ordinal);

    private async Task<object> LoadAsync(string storeId, CancellationToken ct) =>
        await manager.FindByIdAsync(storeId, ct) ?? throw new NotFoundExceptionDomain("OAuth client");

    private static void Apply(OpenIddictApplicationDescriptor d, ApplicationKindDomain kind, OAuthSettingsInputContracts settings)
    {
        d.Permissions.UnionWith([Permissions.Endpoints.Token, Permissions.Endpoints.Revocation]);
        // Authorization services: explicit per client (audience nexid-authz through the scope store).
        foreach (var scope in (settings.AuthorizationScopes ?? []).Where(s => NexidScopes.ClientGrantable.Contains(s)).Distinct())
            d.Permissions.Add(Permissions.Prefixes.Scope + scope);
        // RFC 8693: confidential clients only (an exchange is authenticated by the client's own credentials).
        if (settings.TokenExchange == true && kind is ApplicationKindDomain.Web or ApplicationKindDomain.Machine)
            d.Permissions.Add(Permissions.Prefixes.GrantType + GrantTypes.TokenExchange);
        // CIBA: confidential clients only; a machine client (an agent) also gets the user scopes it can ask for.
        if (settings.Ciba == true && kind is ApplicationKindDomain.Web or ApplicationKindDomain.Machine)
        {
            d.Permissions.Add(Permissions.Prefixes.GrantType + NexidScopes.CibaGrantType);
            d.Permissions.UnionWith([Permissions.Scopes.Email, Permissions.Scopes.Profile, Permissions.Scopes.Roles,
                Permissions.Prefixes.Scope + NexidScopes.Groups, Permissions.Prefixes.Scope + NexidScopes.Tenant]);
            if (settings.AllowRefreshTokens) d.Permissions.Add(Permissions.GrantTypes.RefreshToken);
        }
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
