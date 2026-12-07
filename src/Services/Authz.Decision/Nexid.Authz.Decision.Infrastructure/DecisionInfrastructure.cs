using Nexid.Common.Deployment;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Nexid.Authz;
using Nexid.Authz.Clients;
using Nexid.Authz.Hosting;
using Nexid.Authz.Persistence;
using Nexid.Authz.Security;
using Nexid.Authz.Decision.Application.Abstractions;
using Nexid.Authz.Decision.Application.Services;
using Nexid.Authz.Decision.Infrastructure.Engines;
using Nexid.Authz.Decision.Infrastructure.Logging;
using Nexid.Authz.Decision.Infrastructure.Persistence;

namespace Nexid.Authz.Decision.Infrastructure;

/// <summary><c>Authz:Decision</c>.</summary>
public sealed class DecisionOptions
{
    public const string Section = "Authz:Decision";

    /// <summary>Per-attempt timeout of an engine call in milliseconds (default 1500; three attempts at most).</summary>
    public int EngineTimeoutMilliseconds { get; set; } = 1500;

    /// <summary>Public base URL advertised in <c>/.well-known/authzen-configuration</c> (default: the request's own).</summary>
    public string? PublicBaseUrl { get; set; }
}

public static class DecisionInfrastructure
{
    public static IServiceCollection AddDecisionInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddServiceDatabase<DecisionDbContextPersistence>(configuration, DecisionDbContextPersistence.SchemaName);
        services.AddScoped<IDecisionDbContextAbstractions>(sp => sp.GetRequiredService<DecisionDbContextPersistence>());
        services.AddRevisions<DecisionDbContextPersistence>();
        services.AddSubjectFacts(configuration);
        var options = configuration.GetSection(DecisionOptions.Section).Get<DecisionOptions>() ?? new DecisionOptions();
        services.AddOptions<DecisionOptions>().Bind(configuration.GetSection(DecisionOptions.Section));

        services.AddTransient<ServiceTokenHandlerSecurity>();
        var attempt = TimeSpan.FromMilliseconds(Math.Clamp(options.EngineTimeoutMilliseconds, 100, 30_000));
        foreach (var engine in ServiceNames.Engines)
        {
            services.AddHttpClient(HttpEngineClientEngines.ClientName(engine), c => c.BaseAddress = new Uri(ServiceClients.BaseAddress(configuration, engine)))
                .AddModuleGate(ServiceNames.Host(engine))
                .AddHttpMessageHandler<ServiceTokenHandlerSecurity>()
                .AddStandardResilienceHandler(o =>
                {
                    o.AttemptTimeout.Timeout = attempt;
                    o.TotalRequestTimeout.Timeout = attempt * 3;
                    o.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(Math.Max(10, attempt.TotalSeconds * 2 + 1));
                    o.Retry.MaxRetryAttempts = 1;
                    o.Retry.ShouldHandle = args => ValueTask.FromResult(HttpClientResiliencePredicates.IsTransient(args.Outcome));
                });
        }
        services.AddSingleton<IEngineClientAbstractions, HttpEngineClientEngines>();

        services.AddSingleton<DecisionLogQueueLogging>();
        services.AddSingleton<IDecisionLogAbstractions>(sp => sp.GetRequiredService<DecisionLogQueueLogging>());
        services.AddHostedService<DecisionLogWriterLogging>();

        services.AddScoped<DecisionSnapshotsServices>();
        services.AddScoped<PolicyDecisionPointServices>();
        services.AddScoped<EntitlementService>();
        return services;
    }
}
