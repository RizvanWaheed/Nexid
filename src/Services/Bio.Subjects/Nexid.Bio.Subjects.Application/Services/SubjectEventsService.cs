using Nexid.Auth.Auditing;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.SharedKernel;
using Nexid.Bio.Subjects.Domain;

namespace Nexid.Bio.Subjects.Application.Services;

/// <summary>Integration events and audit entries of the subject lifecycle; the version is the subject's last change time.</summary>
public static class SubjectEventsService
{
    public static void Registered(IEventPublisherMessaging events, BiometricSubject s, Guid tenantId) =>
        events.Enqueue(new BiometricSubjectRegisteredEvents(s.Id, s.ExternalId, s.UserId, s.Status.ToString(), s.UpdatedAt) { TenantId = tenantId });

    public static void StatusChanged(IEventPublisherMessaging events, BiometricSubject s, Guid tenantId) =>
        events.Enqueue(new BiometricSubjectStatusChangedEvents(s.Id, s.ExternalId, s.UserId, s.Status.ToString(), s.UpdatedAt) { TenantId = tenantId });

    public static void Deleted(IEventPublisherMessaging events, BiometricSubject s, DateTimeOffset at, Guid tenantId) =>
        events.Enqueue(new BiometricSubjectDeletedEvents(s.Id, s.UserId, at) { TenantId = tenantId });

    public static void Audit(IAuditPublisherAuditing audit, string eventType, string actor, BiometricSubject s, Guid tenantId) =>
        audit.Enqueue(new AuditEntryAuditing(eventType, AuditOutcomeDomain.Success)
        {
            TenantId = tenantId,
            ActorType = actor.StartsWith("user:", StringComparison.Ordinal) ? "user" : actor.StartsWith("client:", StringComparison.Ordinal) ? "client" : "service",
            ActorId = actor.Contains(':') ? actor[(actor.IndexOf(':') + 1)..] : actor,
            TargetType = "biometric_subject",
            TargetId = s.Id.ToString(),
            Data = new { externalId = s.ExternalId, userId = s.UserId, status = s.Status.ToString() },
        });
}
