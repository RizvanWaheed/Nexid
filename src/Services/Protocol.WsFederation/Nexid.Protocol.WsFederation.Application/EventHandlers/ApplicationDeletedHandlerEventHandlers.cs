using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Protocol.WsFederation.Application.Services;

namespace Nexid.Protocol.WsFederation.Application.EventHandlers;

public sealed class ApplicationDeletedHandlerEventHandlers(RelyingPartyAdminService relyingParties) : EventHandlerMessaging<ApplicationDeletedEvents>
{
    protected override Task HandleAsync(ApplicationDeletedEvents e, CancellationToken ct) => relyingParties.DeleteForApplicationAsync(e.ApplicationId, ct);
}
