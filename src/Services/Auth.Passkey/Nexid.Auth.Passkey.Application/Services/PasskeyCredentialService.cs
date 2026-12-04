using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Auth.Contracts;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Passkey.Application.Abstractions;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Passkey.Application.Services;

/// <summary>Passkey credential lifecycle (removal on user request, admin MFA reset and erasure).</summary>
public sealed class PasskeyCredentialService(IPasskeyDbContextAbstractions db, IEventPublisherMessaging events, IAuditPublisherAuditing audit)
{
    public const string Method = "webauthn";

    public async Task RemoveAsync(Guid userId, Guid credentialId, CancellationToken ct)
    {
        var credential = await db.Credentials.FirstOrDefaultAsync(c => c.Id == credentialId && c.UserId == userId, ct) ?? throw new NotFoundExceptionDomain("Security key");
        db.Credentials.Remove(credential);
        if (!await db.Credentials.AnyAsync(c => c.UserId == userId && c.Id != credentialId, ct))
            events.Enqueue(new FactorRemovedEvents(userId, Method) { TenantId = credential.TenantId });
        audit.Enqueue(new AuditEntryAuditing("user.mfa.removed") { TargetType = "user", TargetId = userId.ToString(), Data = new { method = Method, credential.Nickname } });
        await db.SaveChangesAsync(ct);
    }

    public async Task RemoveAllAsync(Guid userId, Guid? tenantId, string reason, CancellationToken ct)
    {
        var removed = await db.Credentials.IgnoreQueryFilters().Where(c => c.UserId == userId).ExecuteDeleteAsync(ct);
        if (removed == 0) return;
        events.Enqueue(new FactorRemovedEvents(userId, Method) { TenantId = tenantId });
        audit.Enqueue(new AuditEntryAuditing("user.mfa.removed") { TenantId = tenantId, TargetType = "user", TargetId = userId.ToString(), Data = new { method = Method, removed, reason } });
        await db.SaveChangesAsync(ct);
    }
}
