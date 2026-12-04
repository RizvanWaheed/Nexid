using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Nexid.Audit.Application.Abstractions;
using Nexid.Common.Cqrs;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Audit.Application.Features.Admin.Webhooks;

/// <summary>Handles <see cref="RetryDeliveryCommandWebhooks"/> (POST <c>/api/admin/webhooks/deliveries/{deliveryId:guid}/retry</c>: Retry a webhook delivery).</summary>
public sealed class RetryDeliveryCommandHandlerWebhooks(IAuditDbContextAbstractions db, TimeProvider time) : ICommandHandlerCqrs<RetryDeliveryCommandWebhooks, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(RetryDeliveryCommandWebhooks command, CancellationToken ct)
    {
        var deliveryId = command.DeliveryId;
        var delivery = await db.WebhookDeliveries.FirstOrDefaultAsync(d => d.Id == deliveryId, ct) ?? throw new NotFoundExceptionDomain("Delivery");
        delivery.Status = DeliveryStatusDomain.Pending;
        delivery.Attempts = 0;
        delivery.NextAttemptAt = time.GetUtcNow();
        delivery.LockedUntil = null;
        await db.SaveChangesAsync(ct);
        return OutcomeCqrs.Accepted();
    }
}
