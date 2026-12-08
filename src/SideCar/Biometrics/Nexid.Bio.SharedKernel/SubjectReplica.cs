using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Domain;

/// <summary>
/// A modality service's copy of a biometric subject, kept in step by subject events. The version makes replays and
/// out-of-order delivery harmless, and a tombstone stops a late "registered" event from resurrecting an erased subject.
/// </summary>
public sealed class SubjectReplica : ITenantOwnedDomain
{
    public const int ExternalIdMaxLength = 128;

    /// <summary>External id of a tombstone for a subject this service never saw (Oracle stores empty strings as NULL).</summary>
    public const string ErasedExternalId = "(erased)";

    public Guid SubjectId { get; set; }
    public Guid TenantId { get; set; }
    public required string ExternalId { get; set; }

    /// <summary>The Nexid user this subject belongs to, when it is a user's own biometric identity (sign-in).</summary>
    public Guid? UserId { get; set; }

    public BiometricSubjectStatusDomain Status { get; set; }
    public bool IsDeleted { get; set; }
    public DateTimeOffset Version { get; set; }

    public bool IsActive => !IsDeleted && Status == BiometricSubjectStatusDomain.Active;

    public static SubjectReplica Create(Guid subjectId, string? externalId, Guid? userId, BiometricSubjectStatusDomain status, DateTimeOffset version)
    {
        if (subjectId == Guid.Empty) throw new DomainValidationExceptionDomain("A subject id is required.");
        return new SubjectReplica { SubjectId = subjectId, ExternalId = Normalize(externalId), UserId = userId, Status = status, Version = version };
    }

    /// <summary>Applies a newer change; returns false for a stale change or a tombstoned subject.</summary>
    public bool Apply(string? externalId, Guid? userId, BiometricSubjectStatusDomain status, DateTimeOffset version)
    {
        if (IsDeleted || version < Version) return false;
        ExternalId = Normalize(externalId);
        UserId = userId ?? UserId;
        Status = status;
        Version = version;
        return true;
    }

    public bool MarkDeleted(DateTimeOffset version)
    {
        if (IsDeleted) return false;
        IsDeleted = true;
        if (version > Version) Version = version;
        return true;
    }

    private static string Normalize(string? externalId)
    {
        var value = externalId?.Trim();
        if (string.IsNullOrEmpty(value)) return ErasedExternalId;
        return value.Length <= ExternalIdMaxLength ? value : value[..ExternalIdMaxLength];
    }
}
