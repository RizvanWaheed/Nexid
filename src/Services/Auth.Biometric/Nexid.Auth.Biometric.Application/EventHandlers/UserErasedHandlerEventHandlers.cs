using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Biometric.Application.Services;

namespace Nexid.Auth.Biometric.Application.EventHandlers;

/// <summary>Removes the factors of an erased user (the templates go with the subject in bio-subjects).</summary>
public sealed class UserErasedHandlerEventHandlers(BiometricFactorService factors) : EventHandlerMessaging<UserErasedEvents>
{
    protected override Task HandleAsync(UserErasedEvents e, CancellationToken ct) => e.TenantId is Guid tenantId ? factors.RemovedAsync(tenantId, e.UserId, null, ct) : Task.CompletedTask;
}
