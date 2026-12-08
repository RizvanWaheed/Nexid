using Nexid.Auth.Biometric.Application.Services;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;

namespace Nexid.Auth.Biometric.Application.EventHandlers;

/// <summary>A modality service signed a user in: records the factor's last use for the account page.</summary>
public sealed class BiometricSignedInHandlerEventHandlers(BiometricFactorService factors) : EventHandlerMessaging<BiometricSignedInEvents>
{
    protected override Task HandleAsync(BiometricSignedInEvents e, CancellationToken ct) =>
        e.TenantId is Guid tenantId ? factors.UsedAsync(tenantId, e.UserId, e.Modality, e.OccurredAt, ct) : Task.CompletedTask;
}
