using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Biometric.Application.Services;

namespace Nexid.Auth.Biometric.Application.EventHandlers;

/// <summary>A template was enrolled for a user's subject: the user now has the biometric factor.</summary>
public sealed class BiometricEnrolledHandlerEventHandlers(BiometricFactorService factors) : EventHandlerMessaging<BiometricEnrolledEvents>
{
    protected override Task HandleAsync(BiometricEnrolledEvents e, CancellationToken ct) => e.UserId is Guid userId && e.TenantId is Guid tenantId ? factors.EnrolledAsync(tenantId, userId, e.Modality, e.OccurredAt, ct) : Task.CompletedTask;
}
