using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Audit.Application.Services;

namespace Nexid.Audit.Application.EventHandlers;

public sealed class AuditRecordedHandlerEventHandlers(AuditWriterServices writer) : EventHandlerMessaging<AuditRecordedEvents>
{
    protected override Task HandleAsync(AuditRecordedEvents e, CancellationToken ct) => writer.AppendAsync(e, ct: ct);
}
