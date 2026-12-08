using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Biometric.Application.Services;

namespace Nexid.Auth.Biometric.Application.EventHandlers;

/// <summary>The last template of a modality was removed: the factor goes away.</summary>
public sealed class BiometricRemovedHandlerEventHandlers(BiometricFactorService factors) : EventHandlerMessaging<BiometricRemovedEvents>
{
    protected override Task HandleAsync(BiometricRemovedEvents e, CancellationToken ct) => e.UserId is Guid userId && e.TenantId is Guid tenantId && e.RemainingTemplates == 0 ? factors.RemovedAsync(tenantId, userId, e.Modality, ct) : Task.CompletedTask;
}
