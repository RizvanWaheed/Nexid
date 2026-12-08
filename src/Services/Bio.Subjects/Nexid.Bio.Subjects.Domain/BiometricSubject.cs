using Nexid.Bio.Domain;
using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Subjects.Domain;

/// <summary>
/// A person known to the biometric services of a tenant. <see cref="ExternalId"/> is the caller's own key (employee or
/// citizen number…); <see cref="UserId"/> links the subject to a Nexid user for biometric sign-in, in which case the
/// subject id is the user id. Templates live in the modality services.
/// </summary>
public sealed class BiometricSubject : ITenantOwnedDomain
{
    public const int ExternalIdMaxLength = 128;
    public const int DisplayNameMaxLength = 200;

    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public string ExternalId { get; private set; } = string.Empty;

    /// <summary>Optional; NULL when empty (Oracle stores empty strings as NULL).</summary>
    public string? DisplayName { get; private set; }

    public Guid? UserId { get; private set; }
    public BiometricSubjectStatusDomain Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private BiometricSubject()
    {
    }

    public static BiometricSubject Create(Guid id, string? externalId, string? displayName, Guid? userId, DateTimeOffset now)
    {
        if (id == Guid.Empty) throw new DomainValidationExceptionDomain("A subject id is required.");
        if (userId is Guid user && user != id) throw new DomainValidationExceptionDomain("A user's biometric subject has the user's id.");
        return new BiometricSubject
        {
            Id = id,
            ExternalId = NormalizeExternalId(externalId),
            DisplayName = NormalizeDisplayName(displayName),
            UserId = userId,
            Status = BiometricSubjectStatusDomain.Active,
            CreatedAt = now,
            UpdatedAt = now,
        };
    }

    /// <summary>The subject of a Nexid user (id = user id, external id <c>user:{id}</c>).</summary>
    public static BiometricSubject ForUser(Guid userId, string? displayName, DateTimeOffset now) =>
        Create(userId, ExternalIdOfUser(userId), displayName, userId, now);

    public static string ExternalIdOfUser(Guid userId) => $"user:{userId:D}";

    public void Rename(string? displayName, DateTimeOffset now)
    {
        DisplayName = NormalizeDisplayName(displayName);
        UpdatedAt = now;
    }

    /// <summary>Returns false when unchanged.</summary>
    public bool ChangeStatus(BiometricSubjectStatusDomain status, DateTimeOffset now)
    {
        if (!Enum.IsDefined(status)) throw new DomainValidationExceptionDomain("Unknown subject status.");
        if (status == Status) return false;
        Status = status;
        UpdatedAt = now;
        return true;
    }

    private static string NormalizeExternalId(string? value)
    {
        var external = value?.Trim();
        if (string.IsNullOrEmpty(external)) throw new DomainValidationExceptionDomain("An external id is required.");
        if (external.Length > ExternalIdMaxLength) throw new DomainValidationExceptionDomain($"The external id must be at most {ExternalIdMaxLength} characters.");
        return external;
    }

    private static string? NormalizeDisplayName(string? value)
    {
        var name = value?.Trim() ?? string.Empty;
        if (name.Length > DisplayNameMaxLength) throw new DomainValidationExceptionDomain($"The display name must be at most {DisplayNameMaxLength} characters.");
        return name.Length == 0 ? null : name;
    }
}
