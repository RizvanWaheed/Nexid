using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Bio.Domain;
using Nexid.Bio.Services;

namespace Nexid.Bio.EventHandlers;

/// <summary>Applies <see cref="BiometricSubjectDeletedEvents"/> to this modality's subject replica.</summary>
public sealed class BiometricSubjectDeletedHandlerEventHandlers(SubjectSynchronizerService synchronizer) : EventHandlerMessaging<BiometricSubjectDeletedEvents>
{
    protected override Task HandleAsync(BiometricSubjectDeletedEvents e, CancellationToken ct)
    {
        if (e.TenantId is not Guid tenantId) return Task.CompletedTask;
        return synchronizer.EraseAsync(tenantId, e.SubjectId, e.Version, "service:" + ModalityRoutesDomain.SubjectsService, ct);
    }
}
