using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenIddict.Abstractions;

namespace Nexid.Protocols.OpenIddict;

/// <summary>
/// Registers the API scopes in the OpenIddict scope store with their resource — <c>authz.*</c> → <c>nexid-authz</c>,
/// <c>biometrics.*</c> → <c>nexid-biometrics</c> — so access tokens granted any of them carry that audience (see
/// <see cref="TokenPrincipalFactory.ResourcesAsync"/>) and are accepted by those services. Idempotent; safe when several
/// replicas start at once.
/// </summary>
public static class AuthorizationScopes
{
    private static readonly Dictionary<string, (string Description, string Resource)> Descriptions = new(StringComparer.Ordinal)
    {
        [NexidScopes.AuthzCheck] = ("Ask for authorization decisions", NexidScopes.AuthzResource),
        [NexidScopes.AuthzRead] = ("Read authorization roles, groups, policies and relationships", NexidScopes.AuthzResource),
        [NexidScopes.AuthzAdmin] = ("Manage authorization roles, groups, policies and relationships", NexidScopes.AuthzResource),
        [NexidScopes.BiometricsRead] = ("Read biometric subjects and template metadata", NexidScopes.BiometricsResource),
        [NexidScopes.BiometricsEnroll] = ("Register subjects and enroll biometrics", NexidScopes.BiometricsResource),
        [NexidScopes.BiometricsVerify] = ("Verify a person's biometrics (1:1)", NexidScopes.BiometricsResource),
        [NexidScopes.BiometricsIdentify] = ("Identify people by biometrics (1:N)", NexidScopes.BiometricsResource),
        [NexidScopes.BiometricsAdmin] = ("Manage biometric subjects and templates", NexidScopes.BiometricsResource),
    };

    public static async Task EnsureAsync(IServiceProvider services, CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        var manager = scope.ServiceProvider.GetRequiredService<IOpenIddictScopeManager>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(AuthorizationScopes));
        foreach (var (name, (description, resource)) in Descriptions)
        {
            try
            {
                if (await manager.FindByNameAsync(name, ct) is { } existing)
                {
                    var current = new OpenIddictScopeDescriptor();
                    await manager.PopulateAsync(current, existing, ct);
                    if (current.Resources.Contains(resource)) continue;
                    current.Resources.Add(resource);
                    await manager.UpdateAsync(existing, current, ct);
                    continue;
                }
                var descriptor = new OpenIddictScopeDescriptor { Name = name, DisplayName = description, Description = description };
                descriptor.Resources.Add(resource);
                await manager.CreateAsync(descriptor, ct);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                // Another replica created it first (unique name) or the store is briefly unavailable: next start retries.
                logger.LogWarning(ex, "API scope {Scope} could not be registered now", name);
            }
        }
    }
}
