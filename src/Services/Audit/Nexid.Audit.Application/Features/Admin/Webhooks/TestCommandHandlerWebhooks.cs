using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Nexid.Audit.Application.Abstractions;
using Nexid.Audit.Application.Contracts;
using Nexid.Audit.Application.Services;
using Nexid.Common.Cqrs;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Audit.Application.Features.Admin.Webhooks;

/// <summary>Handles <see cref="TestCommandWebhooks"/> (POST <c>/api/admin/webhooks/{id:guid}/test</c>: Send a test event).</summary>
public sealed class TestCommandHandlerWebhooks(ITenantContextTenancy tc, ICurrentUserSecurity me, IAuditDbContextAbstractions db, AuditWriterServices writer, IInternalTokenServiceSecurity tokens) : ICommandHandlerCqrs<TestCommandWebhooks, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(TestCommandWebhooks command, CancellationToken ct)
    {
        var id = command.Id;
        var tenant = tc.Require();
        tenant.EnsureFeature(PlanFeatureDomain.SiemWebhooks);
        if (!await db.WebhookSubscriptions.AnyAsync(w => w.Id == id, ct)) throw new NotFoundExceptionDomain("Webhook");
        var ev = await writer.AppendAsync(new AuditRecordedEvents(tokens.ServiceName, "siem.test", AuditOutcomeDomain.Success, "user", me.UserId.ToString(), me.DisplayName,
            "webhook", id.ToString(), null, null, null, me.SessionId?.ToString(), "{\"message\":\"Test event from the admin portal\"}") { TenantId = tenant.Id }, id, ct);
        return OutcomeCqrs.Accepted(value: new TestWebhookResponseContracts(ev!.Sequence));
    }
}
