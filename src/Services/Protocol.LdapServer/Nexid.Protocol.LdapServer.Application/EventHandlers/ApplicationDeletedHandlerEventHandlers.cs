using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Protocol.LdapServer.Application.Services;

namespace Nexid.Protocol.LdapServer.Application.EventHandlers;

public sealed class ApplicationDeletedHandlerEventHandlers(LdapApplicationAdminService admin) : EventHandlerMessaging<ApplicationDeletedEvents>
{
    protected override Task HandleAsync(ApplicationDeletedEvents e, CancellationToken ct) => admin.DeleteForApplicationAsync(e.ApplicationId, ct);
}
