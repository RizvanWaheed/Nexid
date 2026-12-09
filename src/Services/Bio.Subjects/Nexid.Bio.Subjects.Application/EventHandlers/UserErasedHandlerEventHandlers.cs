using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.SharedKernel;
using Nexid.Bio.Subjects.Application.Services;

namespace Nexid.Bio.Subjects.Application.EventHandlers;

/// <summary>Erases the biometric subject (and so every template) of an erased user.</summary>
public sealed class UserErasedHandlerEventHandlers(SubjectLifecycleService lifecycle) : EventHandlerMessaging<UserErasedEvents>
{
    protected override Task HandleAsync(UserErasedEvents e, CancellationToken ct) => e.TenantId is Guid tenantId ? lifecycle.DeleteAsync(null, e.UserId, "service:directory", required: false, ct, tenantId) : Task.CompletedTask;
}
