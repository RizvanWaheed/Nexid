using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Bio.Domain;
using Nexid.Bio.Services;

namespace Nexid.Bio.EventHandlers;

/// <summary>Applies <see cref="BiometricSubjectStatusChangedEvents"/> to this modality's subject replica.</summary>
public sealed class BiometricSubjectStatusChangedHandlerEventHandlers(SubjectSynchronizerService synchronizer) : EventHandlerMessaging<BiometricSubjectStatusChangedEvents>
{
    protected override Task HandleAsync(BiometricSubjectStatusChangedEvents e, CancellationToken ct)
    {
        if (e.TenantId is not Guid tenantId) return Task.CompletedTask;
        return synchronizer.ApplyAsync(tenantId, e.SubjectId, e.ExternalId, e.UserId, Parse(e.Status), e.Version, ct);
    }

    private static BiometricSubjectStatusDomain Parse(string status) =>
        Enum.TryParse<BiometricSubjectStatusDomain>(status, out var s) ? s : BiometricSubjectStatusDomain.Suspended;
}
