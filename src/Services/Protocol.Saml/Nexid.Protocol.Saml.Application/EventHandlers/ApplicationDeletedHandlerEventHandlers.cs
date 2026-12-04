using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Protocol.Saml.Application.Services;

namespace Nexid.Protocol.Saml.Application.EventHandlers;

public sealed class ApplicationDeletedHandlerEventHandlers(ServiceProviderAdminService serviceProviders) : EventHandlerMessaging<ApplicationDeletedEvents>
{
    protected override Task HandleAsync(ApplicationDeletedEvents e, CancellationToken ct) => serviceProviders.DeleteForApplicationAsync(e.ApplicationId, ct);
}
