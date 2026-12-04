using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Nexid.Audit.Application.Abstractions;
using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Audit.Application.Features.Admin.Webhooks;

/// <summary>Handles <see cref="DeleteCommandWebhooks"/> (DELETE <c>/api/admin/webhooks/{id:guid}</c>: Delete webhook).</summary>
public sealed class DeleteCommandHandlerWebhooks(IAuditDbContextAbstractions db, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<DeleteCommandWebhooks, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DeleteCommandWebhooks command, CancellationToken ct)
    {
        var id = command.Id;
        var hook = await db.WebhookSubscriptions.FirstOrDefaultAsync(w => w.Id == id, ct) ?? throw new NotFoundExceptionDomain("Webhook");
        db.WebhookSubscriptions.Remove(hook);
        audit.Enqueue(new AuditEntryAuditing("admin.webhook.deleted") { TargetType = "webhook", TargetId = id.ToString(), Data = new { hook.Name } });
        await db.SaveChangesAsync(ct);
        return OutcomeCqrs.NoContent();
    }
}
