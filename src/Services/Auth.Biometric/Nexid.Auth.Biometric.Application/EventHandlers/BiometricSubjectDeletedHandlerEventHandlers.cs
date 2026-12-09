using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Biometric.Application.Services;

namespace Nexid.Auth.Biometric.Application.EventHandlers;

/// <summary>A user's subject was deleted (erasure, MFA reset): every biometric factor goes away.</summary>
public sealed class BiometricSubjectDeletedHandlerEventHandlers(BiometricFactorService factors) : EventHandlerMessaging<BiometricSubjectDeletedEvents>
{
    protected override Task HandleAsync(BiometricSubjectDeletedEvents e, CancellationToken ct) => e.UserId is Guid userId && e.TenantId is Guid tenantId ? factors.RemovedAsync(tenantId, userId, null, ct) : Task.CompletedTask;
}
