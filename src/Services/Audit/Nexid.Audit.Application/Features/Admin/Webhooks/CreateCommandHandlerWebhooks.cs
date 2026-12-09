using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Nexid.Audit.Application.Abstractions;
using Nexid.Audit.Application.Contracts;
using Nexid.Audit.Application.Services;
using Nexid.Audit.Domain;
using Nexid.Auth.Auditing;
using Nexid.Auth.Security;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Tenancy;
using Nexid.Auth;
using Nexid.Common.Cqrs;
using static Nexid.Audit.Application.Features.Admin.AdminWebhookSupportAdmin;

namespace Nexid.Audit.Application.Features.Admin.Webhooks;

/// <summary>Handles <see cref="CreateCommandWebhooks"/> (POST <c>/api/admin/webhooks</c>: Create webhook).</summary>
public sealed class CreateCommandHandlerWebhooks(ITenantContextTenancy tc, IAuditDbContextAbstractions db, ISecretProtectorSecurity secrets, IOptions<NexidOptions> options, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<CreateCommandWebhooks, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(CreateCommandWebhooks command, CancellationToken ct)
    {
        var input = command.Input;
        tc.Require().EnsureFeature(PlanFeatureDomain.SiemWebhooks);
        Validate(input, options.Value);
        WebhookUrlPolicyServices.ValidateTransfer(input.Url, tc.Require().DataResidency);
        var secret = SecretGeneratorSecurity.Generate(32);
        var hook = new WebhookSubscription
        {
            Name = input.Name.Trim(), Url = input.Url.Trim(), Format = input.Format, Enabled = input.Enabled,
            EventPrefixes = Normalize(input.EventPrefixes), SecretProtected = secrets.Protect(secret)!,
        };
        db.WebhookSubscriptions.Add(hook);
        audit.Enqueue(new AuditEntryAuditing("admin.webhook.created") { TargetType = "webhook", TargetId = hook.Id.ToString(), Data = new { hook.Name, hook.Url } });
        await db.SaveChangesAsync(ct);
        return OutcomeCqrs.Created($"/api/admin/webhooks/{hook.Id}", new CreatedWebhookResponseContracts(hook.Id, secret));
    }
}
