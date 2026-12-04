using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Application.EventHandlers;

public sealed class ApplicationDeletedHandlerEventHandlers(OAuthClientService clients) : EventHandlerMessaging<ApplicationDeletedEvents>
{
    protected override Task HandleAsync(ApplicationDeletedEvents e, CancellationToken ct) => clients.DeleteForApplicationAsync(e.ApplicationId, ct);
}
