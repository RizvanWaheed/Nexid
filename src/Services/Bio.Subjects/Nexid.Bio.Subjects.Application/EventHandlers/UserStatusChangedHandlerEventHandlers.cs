using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.SharedKernel;
using Nexid.Bio.Subjects.Application.Services;

namespace Nexid.Bio.Subjects.Application.EventHandlers;

/// <summary>Suspends the biometric subject of a disabled or locked user, and reactivates it with the account.</summary>
public sealed class UserStatusChangedHandlerEventHandlers(SubjectLifecycleService lifecycle) : EventHandlerMessaging<UserStatusChangedEvents>
{
    protected override Task HandleAsync(UserStatusChangedEvents e, CancellationToken ct) => e.TenantId is Guid tenantId ? lifecycle.SetUserStatusAsync(e.UserId, tenantId, e.Status == UserStatusDomain.Active, "service:directory", ct) : Task.CompletedTask;
}
