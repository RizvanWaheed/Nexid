using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Protocol.Radius.Application.Services;

namespace Nexid.Protocol.Radius.Application.EventHandlers;

public sealed class ApplicationDeletedHandlerEventHandlers(RadiusClientAdminService admin) : EventHandlerMessaging<ApplicationDeletedEvents>
{
    protected override Task HandleAsync(ApplicationDeletedEvents e, CancellationToken ct) => admin.DeleteForApplicationAsync(e.ApplicationId, ct);
}
