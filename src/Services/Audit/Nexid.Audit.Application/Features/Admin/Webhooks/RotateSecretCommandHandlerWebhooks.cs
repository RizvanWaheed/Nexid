using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Nexid.Audit.Application.Abstractions;
using Nexid.Audit.Application.Contracts;
using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Audit.Application.Features.Admin.Webhooks;

/// <summary>Handles <see cref="RotateSecretCommandWebhooks"/> (POST <c>/api/admin/webhooks/{id:guid}/rotate-secret</c>: Rotate webhook signing secret).</summary>
public sealed class RotateSecretCommandHandlerWebhooks(IAuditDbContextAbstractions db, ISecretProtectorSecurity secrets, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<RotateSecretCommandWebhooks, SigningSecretResponseContracts>
{
    public async Task<SigningSecretResponseContracts> HandleAsync(RotateSecretCommandWebhooks command, CancellationToken ct)
    {
        var id = command.Id;
        var hook = await db.WebhookSubscriptions.FirstOrDefaultAsync(w => w.Id == id, ct) ?? throw new NotFoundExceptionDomain("Webhook");
        var secret = SecretGeneratorSecurity.Generate(32);
        hook.SecretProtected = secrets.Protect(secret)!;
        audit.Enqueue(new AuditEntryAuditing("admin.webhook.secret_rotated") { TargetType = "webhook", TargetId = id.ToString() });
        await db.SaveChangesAsync(ct);
        return new SigningSecretResponseContracts(secret);
    }
}
