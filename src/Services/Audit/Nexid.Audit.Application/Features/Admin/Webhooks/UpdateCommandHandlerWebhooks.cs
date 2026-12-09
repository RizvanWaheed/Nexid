using Nexid.Audit.Application.Services;
using Nexid.Auth.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Nexid.Audit.Application.Abstractions;
using Nexid.Auth;
using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;
using static Nexid.Audit.Application.Features.Admin.AdminWebhookSupportAdmin;

namespace Nexid.Audit.Application.Features.Admin.Webhooks;

/// <summary>Handles <see cref="UpdateCommandWebhooks"/> (PUT <c>/api/admin/webhooks/{id:guid}</c>: Update webhook).</summary>
public sealed class UpdateCommandHandlerWebhooks(ITenantContextTenancy tc, IAuditDbContextAbstractions db, IOptions<NexidOptions> options, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<UpdateCommandWebhooks, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(UpdateCommandWebhooks command, CancellationToken ct)
    {
        var id = command.Id;
        var input = command.Input;
        Validate(input, options.Value);
        WebhookUrlPolicyServices.ValidateTransfer(input.Url, tc.Require().DataResidency);
        var hook = await db.WebhookSubscriptions.FirstOrDefaultAsync(w => w.Id == id, ct) ?? throw new NotFoundExceptionDomain("Webhook");
        hook.Name = input.Name.Trim();
        hook.Url = input.Url.Trim();
        hook.Format = input.Format;
        hook.EventPrefixes = Normalize(input.EventPrefixes);
        hook.Enabled = input.Enabled;
        audit.Enqueue(new AuditEntryAuditing("admin.webhook.updated") { TargetType = "webhook", TargetId = id.ToString(), Data = new { hook.Url, hook.Enabled } });
        await db.SaveChangesAsync(ct);
        return OutcomeCqrs.NoContent();
    }
}
