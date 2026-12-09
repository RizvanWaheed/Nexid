using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Nexid.Audit.Application.Services;
using Nexid.Audit.Domain;
using Nexid.Audit.Infrastructure.Persistence;
using Nexid.Auth.Persistence;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Auth.SharedKernel;

namespace Nexid.Audit.Infrastructure.Workers;

/// <summary>
/// Delivers audit events to SIEM webhooks (Splunk HEC, Sentinel, Elastic, QRadar via HTTP collectors…).
/// Replica-safe: rows are claimed with a conditional-UPDATE lease (portable across engines). Exponential back-off, 12 attempts.
/// </summary>
public sealed class WebhookDispatcherWorkers(IServiceScopeFactory scopes, IHttpClientFactory httpFactory, TimeProvider time, ILogger<WebhookDispatcherWorkers> logger)
    : BackgroundService
{
    public const string HttpClientName = "siem-webhooks";
    private const int MaxAttempts = 12;
    private const int BatchSize = 50;

    private static readonly TimeSpan ClaimLease = TimeSpan.FromMinutes(2);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5), time);
        do
        {
            try
            {
                while (await DispatchBatchAsync(stoppingToken) >= BatchSize) { }
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "SIEM webhook dispatch cycle failed");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task<int> DispatchBatchAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<ITenantContextTenancy>().EnterSystemScope();
        var db = scope.ServiceProvider.GetRequiredService<AuditDbContextPersistence>();
        var secrets = scope.ServiceProvider.GetRequiredService<ISecretProtectorSecurity>();
        var tenants = scope.ServiceProvider.GetRequiredService<ITenantDirectoryTenancy>();

        var ids = await ClaimAsync(db, ct);
        if (ids.Count == 0) return 0;

        var deliveries = await db.WebhookDeliveries.IgnoreQueryFilters().Include(d => d.Subscription).Include(d => d.AuditEvent)
            .Where(d => ids.Contains(d.Id)).ToListAsync(ct);
        var client = httpFactory.CreateClient(HttpClientName);
        foreach (var delivery in deliveries) await DeliverAsync(client, delivery, secrets, tenants, ct);
        await db.SaveChangesAsync(ct);
        return ids.Count;
    }

    /// <summary>
    /// Claims due deliveries for this replica: candidates are read, then each is leased with a conditional UPDATE that
    /// only succeeds if no other replica leased it in between (portable replacement for FOR UPDATE SKIP LOCKED).
    /// </summary>
    private async Task<List<Guid>> ClaimAsync(AuditDbContextPersistence db, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        var until = now + ClaimLease;
        var candidates = await db.WebhookDeliveries.IgnoreQueryFilters().AsNoTracking()
            .Where(d => d.Status == DeliveryStatusDomain.Pending && d.NextAttemptAt <= now && (d.LockedUntil == null || d.LockedUntil < now))
            .OrderBy(d => d.NextAttemptAt)
            .Select(d => d.Id)
            .Take(BatchSize)
            .ToListAsync(ct);
        var claimed = new List<Guid>(candidates.Count);
        foreach (var id in candidates)
        {
            var won = await db.WebhookDeliveries.IgnoreQueryFilters()
                .Where(d => d.Id == id && d.Status == DeliveryStatusDomain.Pending && (d.LockedUntil == null || d.LockedUntil < now))
                .ExecuteUpdateAsync(s => s.SetProperty(d => d.LockedUntil, until), ct);
            if (won == 1) claimed.Add(id);
        }
        return claimed;
    }

    private async Task DeliverAsync(HttpClient client, WebhookDelivery delivery, ISecretProtectorSecurity secrets, ITenantDirectoryTenancy tenants, CancellationToken ct)
    {
        var subscription = delivery.Subscription!;
        var ev = delivery.AuditEvent!;
        delivery.Attempts++;
        delivery.LockedUntil = null;

        if (!subscription.Enabled)
        {
            delivery.Status = DeliveryStatusDomain.Failed;
            delivery.LastError = "Subscription disabled.";
            return;
        }

        // Data residency is checked again at delivery: the organisation may have restricted transfers after subscribing.
        if (await tenants.GetByIdAsync(subscription.TenantId, ct) is { } tenant && Uri.TryCreate(subscription.Url, UriKind.Absolute, out var target)
            && !tenant.DataResidency.AllowsHost(target.IdnHost))
        {
            delivery.Status = DeliveryStatusDomain.Failed;
            delivery.LastError = "Blocked by the organisation's data-residency rules (host not allowed).";
            return;
        }

        try
        {
            var (body, mediaType) = subscription.Format == WebhookFormatDomain.Cef ? (WebhookPayloadsServices.ToCef(ev), "text/plain") : (WebhookPayloadsServices.ToJson(ev), "application/json");
            var timestamp = time.GetUtcNow().ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
            var signature = WebhookPayloadsServices.Sign(secrets.Unprotect(subscription.SecretProtected) ?? string.Empty, timestamp, body);

            using var request = new HttpRequestMessage(HttpMethod.Post, subscription.Url)
            {
                Content = new StringContent(body, Encoding.UTF8, new MediaTypeHeaderValue(mediaType)),
            };
            request.Headers.Add("X-Nexid-Signature", $"t={timestamp},v1={signature}");
            request.Headers.Add("X-Nexid-Event", ev.EventType);
            request.Headers.Add("X-Nexid-Delivery", delivery.Id.ToString());

            using var response = await client.SendAsync(request, ct);
            delivery.LastStatusCode = (int)response.StatusCode;
            if (response.IsSuccessStatusCode)
            {
                delivery.Status = DeliveryStatusDomain.Succeeded;
                delivery.DeliveredAt = time.GetUtcNow();
                delivery.LastError = null;
                return;
            }
            delivery.LastError = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            delivery.LastError = ex.Message.Length > 500 ? ex.Message[..500] : ex.Message;
        }

        if (delivery.Attempts >= MaxAttempts)
        {
            delivery.Status = DeliveryStatusDomain.Failed;
            logger.LogWarning("Webhook delivery {DeliveryId} abandoned after {Attempts} attempts", delivery.Id, delivery.Attempts);
            return;
        }
        delivery.NextAttemptAt = time.GetUtcNow() + TimeSpan.FromSeconds(Math.Min(3600, 10 * Math.Pow(2, delivery.Attempts - 1)));
    }
}
