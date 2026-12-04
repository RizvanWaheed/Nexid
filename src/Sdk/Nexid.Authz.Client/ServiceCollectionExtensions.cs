using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Nexid.Authz.Client.AspNetCore;

namespace Nexid.Authz.Client;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IAuthzClient"/> (section <c>NexidAuthz</c>), the client-credentials token handler when a
    /// client id is configured, and the <see cref="AccessRequirementAspNetCore"/> handler. Use <c>RequireAccess(...)</c> on
    /// endpoints or <c>policy.AddRequirements(new AccessRequirementAspNetCore(...))</c> in authorization policies.
    /// </summary>
    public static IServiceCollection AddNexidAuthz(this IServiceCollection services, IConfiguration configuration, Action<AuthzClientOptions>? configure = null)
    {
        var section = configuration.GetSection(AuthzClientOptions.Section);
        var builder = services.AddOptions<AuthzClientOptions>().Bind(section);
        if (configure is not null) builder.Configure(configure);
        builder.Validate(o => o.BaseAddress is not null, "NexidAuthz:BaseAddress is required.");
        services.TryAddSingleton(TimeProvider.System);
        services.AddHttpClient(ClientCredentialsTokenProvider.TokenClient);
        services.TryAddSingleton<ClientCredentialsTokenProvider>();

        var configured = section.Get<AuthzClientOptions>() ?? new AuthzClientOptions();
        configure?.Invoke(configured);
        Configure(services.AddHttpClient<IAuthzClient, AuthzClient>(BaseAddress), configured);

        // Entitlements (token claims, the platform's shared cache, or the API, per the tenant's access profile).
        services.AddHttpContextAccessor();
        services.TryAddSingleton<EntitlementsCache>();
        Configure(services.AddHttpClient<IEntitlementsProvider, EntitlementsProvider>(BaseAddress), configured);

        services.AddTransient<IAuthorizationHandler, AccessRequirementHandlerAspNetCore>();
        services.AddTransient<IAuthorizationHandler, PermissionRequirementHandlerAspNetCore>();
        return services;
    }

    private static void BaseAddress(IServiceProvider sp, HttpClient c)
    {
        var o = sp.GetRequiredService<IOptions<AuthzClientOptions>>().Value;
        c.BaseAddress = new Uri(o.BaseAddress!.ToString().TrimEnd('/') + "/");
    }

    private static void Configure(IHttpClientBuilder http, AuthzClientOptions configured)
    {
        // The token handler is shared (one cached token per application), so it must not be pooled per client.
        if (configured.ClientId is not null)
            http.AddHttpMessageHandler(sp => new SharedHandler(sp.GetRequiredService<ClientCredentialsTokenProvider>()));
        http.AddStandardResilienceHandler(o =>
        {
            o.AttemptTimeout.Timeout = configured.Timeout;
            o.TotalRequestTimeout.Timeout = configured.Timeout * 3;
            o.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(Math.Max(10, configured.Timeout.TotalSeconds * 2 + 1));
            o.Retry.MaxRetryAttempts = 1;
        });
    }

    /// <summary>Wraps the singleton token handler so the factory can own a fresh delegating handler per pipeline.</summary>
    private sealed class SharedHandler(ClientCredentialsTokenProvider inner) : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var token = await inner.GetTokenAsync(ct);
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            return await base.SendAsync(request, ct);
        }
    }
}
