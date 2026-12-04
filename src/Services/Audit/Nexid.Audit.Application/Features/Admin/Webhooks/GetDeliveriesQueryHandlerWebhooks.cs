using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Nexid.Audit.Application.Abstractions;
using Nexid.Audit.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Audit.Application.Features.Admin.Webhooks;

/// <summary>Handles <see cref="GetDeliveriesQueryWebhooks"/> (GET <c>/api/admin/webhooks/{id:guid}/deliveries</c>: List deliveries of webhook).</summary>
public sealed class GetDeliveriesQueryHandlerWebhooks([FromKeyedServices(DataSourcesCqrs.Read)] IAuditDbContextAbstractions db) : IQueryHandlerCqrs<GetDeliveriesQueryWebhooks, List<DeliveryViewContracts>>
{
    public async Task<List<DeliveryViewContracts>> HandleAsync(GetDeliveriesQueryWebhooks query, CancellationToken ct)
    {
        var id = query.Id;
        return await db.WebhookDeliveries.AsNoTracking().Where(d => d.SubscriptionId == id).OrderByDescending(d => d.NextAttemptAt).Take(200)
                .Select(d => new DeliveryViewContracts(d.Id, d.Status, d.Attempts, d.NextAttemptAt, d.DeliveredAt, d.LastStatusCode, d.LastError, d.AuditEvent!.EventType, d.AuditEvent.Sequence))
                .ToListAsync(ct);
    }
}
