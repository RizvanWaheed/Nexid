using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenIddict.Abstractions;

namespace Nexid.Protocols.OpenIddict;

/// <summary>
/// Registers the <c>authz.*</c> scopes in the OpenIddict scope store with the resource <c>nexid-authz</c>, so access
/// tokens granted any of them carry that audience (see <see cref="TokenPrincipalFactory.ResourcesAsync"/>) and are
/// accepted by the authorization services. Idempotent; safe when several replicas start at once.
/// </summary>
public static class AuthorizationScopes
{
    private static readonly Dictionary<string, string> Descriptions = new(StringComparer.Ordinal)
    {
        [NexidScopes.AuthzCheck] = "Ask for authorization decisions",
        [NexidScopes.AuthzRead] = "Read authorization roles, groups, policies and relationships",
        [NexidScopes.AuthzAdmin] = "Manage authorization roles, groups, policies and relationships",
    };

    public static async Task EnsureAsync(IServiceProvider services, CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        var manager = scope.ServiceProvider.GetRequiredService<IOpenIddictScopeManager>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(AuthorizationScopes));
        foreach (var (name, description) in Descriptions)
        {
            try
            {
                if (await manager.FindByNameAsync(name, ct) is { } existing)
                {
                    var current = new OpenIddictScopeDescriptor();
                    await manager.PopulateAsync(current, existing, ct);
                    if (current.Resources.Contains(NexidScopes.AuthzResource)) continue;
                    current.Resources.Add(NexidScopes.AuthzResource);
                    await manager.UpdateAsync(existing, current, ct);
                    continue;
                }
                var descriptor = new OpenIddictScopeDescriptor { Name = name, DisplayName = description, Description = description };
                descriptor.Resources.Add(NexidScopes.AuthzResource);
                await manager.CreateAsync(descriptor, ct);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                // Another replica created it first (unique name) or the store is briefly unavailable: next start retries.
                logger.LogWarning(ex, "Authorization scope {Scope} could not be registered now", name);
            }
        }
    }
}
