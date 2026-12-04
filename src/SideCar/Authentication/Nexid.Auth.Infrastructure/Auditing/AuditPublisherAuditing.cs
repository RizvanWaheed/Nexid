using System.Diagnostics;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;

namespace Nexid.Auth.Auditing;

/// <summary>Publishes audit facts as <see cref="AuditRecordedEvents"/> events; the Audit service owns the immutable chain.</summary>
public sealed class AuditPublisherAuditing(IEventPublisherMessaging events, ITenantContextTenancy tenant, ICurrentUserSecurity user, IHttpContextAccessor accessor, InternalTokenServiceSecurity tokens)
    : IAuditPublisherAuditing
{
    public void Enqueue(AuditEntryAuditing entry) => events.Enqueue(Build(entry));

    public Task RecordAsync(AuditEntryAuditing entry, CancellationToken ct = default) => events.PublishAsync(Build(entry), ct);

    private AuditRecordedEvents Build(AuditEntryAuditing entry)
    {
        var http = accessor.HttpContext;
        var actor = user.ActorId?.ToString();
        var ua = http?.Request.Headers.UserAgent.ToString();
        return new AuditRecordedEvents(
            tokens.ServiceName,
            entry.EventType,
            entry.Outcome,
            entry.ActorType ?? (user.IsUser ? "user" : actor is not null ? "user" : http is null ? "system" : user.IsService ? "service" : "anonymous"),
            entry.ActorId ?? actor ?? (user.IsService ? user.CallingService : null),
            entry.ActorDisplay ?? user.DisplayName,
            entry.TargetType,
            entry.TargetId,
            http?.Connection.RemoteIpAddress?.ToString(),
            string.IsNullOrEmpty(ua) ? null : ua.Length > 512 ? ua[..512] : ua,
            Activity.Current?.TraceId.ToString() ?? http?.TraceIdentifier,
            user.SessionId?.ToString(),
            entry.Data is null ? null : JsonSerializer.Serialize(entry.Data, EventTypeRegistryMessaging.Json))
        {
            TenantId = entry.TenantId ?? tenant.TenantId,
        };
    }
}
