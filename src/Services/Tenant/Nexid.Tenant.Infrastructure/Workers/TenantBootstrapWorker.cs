using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nexid.Auth.SharedKernel;
using Nexid.Tenant.Application.Options;
using Nexid.Tenant.Application.Services;
using Nexid.Tenant.Infrastructure.Persistence;

namespace Nexid.Tenant.Infrastructure.Workers;

/// <summary>Creates the bootstrap tenant once the downstream services are reachable (retries with back-off).</summary>
public sealed class TenantBootstrapWorker(IServiceScopeFactory scopes, IOptions<BootstrapOptions> options, ILogger<TenantBootstrapWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var bootstrap = options.Value;
        if (bootstrap is not { AdminPassword.Length: > 0 }) return;

        var delay = TimeSpan.FromSeconds(3);
        for (var attempt = 1; attempt <= 40 && !stoppingToken.IsCancellationRequested; attempt++)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<TenantDbContextPersistence>();
                if (await db.Tenants.AnyAsync(t => t.Slug == bootstrap.Slug, stoppingToken)) return;
                var result = await scope.ServiceProvider.GetRequiredService<TenantProvisioningService>().ProvisionAsync(new ProvisioningRequestServices(
                    bootstrap.Name, bootstrap.Slug, Enum.Parse<SubscriptionPlanDomain>(bootstrap.Plan, ignoreCase: true), null,
                    bootstrap.AdminEmail, bootstrap.AdminPassword, "Administrator", AdminEmailConfirmed: true), "system", stoppingToken);
                logger.LogInformation("Bootstrapped tenant '{Slug}' with administrator {Email}", result.Tenant.Slug, result.Admin.Email);
                return;
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Bootstrap attempt {Attempt} failed: {Message}", attempt, ex.Message);
                await Task.Delay(delay, stoppingToken);
                delay = TimeSpan.FromSeconds(Math.Min(30, delay.TotalSeconds * 1.5));
            }
        }
    }
}
