using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.SharedKernel;
using Nexid.Bio.Subjects.Application.Services;

namespace Nexid.Bio.Subjects.Application.EventHandlers;

/// <summary>An administrator reset the user's second factors: biometric templates count as factors, so they go too.</summary>
public sealed class MfaResetRequestedHandlerEventHandlers(SubjectLifecycleService lifecycle) : EventHandlerMessaging<MfaResetRequestedEvents>
{
    protected override Task HandleAsync(MfaResetRequestedEvents e, CancellationToken ct) => e.TenantId is Guid tenantId ? lifecycle.DeleteAsync(null, e.UserId, "service:directory", required: false, ct, tenantId) : Task.CompletedTask;
}
