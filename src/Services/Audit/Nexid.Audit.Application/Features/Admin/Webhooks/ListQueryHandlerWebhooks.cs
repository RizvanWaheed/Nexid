using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Nexid.Audit.Application.Abstractions;
using Nexid.Audit.Application.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.SharedKernel;

namespace Nexid.Audit.Application.Features.Admin.Webhooks;

/// <summary>Handles <see cref="ListQueryWebhooks"/> (GET <c>/api/admin/webhooks</c>: List webhooks).</summary>
public sealed class ListQueryHandlerWebhooks([FromKeyedServices(DataSourcesCqrs.Read)] IAuditDbContextAbstractions db) : IQueryHandlerCqrs<ListQueryWebhooks, List<WebhookListItemContracts>>
{
    public async Task<List<WebhookListItemContracts>> HandleAsync(ListQueryWebhooks query, CancellationToken ct)
    {
        return await db.WebhookSubscriptions.AsNoTracking().OrderBy(w => w.Name)
                .Select(w => new WebhookListItemContracts(w.Id, w.Name, w.Url, w.Format, w.EventPrefixes, w.Enabled, w.CreatedAt,
                    db.WebhookDeliveries.Count(d => d.SubscriptionId == w.Id && d.Status == DeliveryStatusDomain.Pending),
                    db.WebhookDeliveries.Count(d => d.SubscriptionId == w.Id && d.Status == DeliveryStatusDomain.Failed),
                    db.WebhookDeliveries.Where(d => d.SubscriptionId == w.Id && d.Status == DeliveryStatusDomain.Succeeded).Max(d => (DateTimeOffset?)d.DeliveredAt)))
                .ToListAsync(ct);
    }
}
