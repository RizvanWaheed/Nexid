using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Domain;

/// <summary>
/// An encrypted biometric template (AES-256-GCM envelope bound to tenant, subject, modality, position and algorithm).
/// Raw images are never stored.
/// </summary>
public sealed class BiometricTemplate : ITenantOwnedDomain
{
    public const int AlgorithmMaxLength = 64;
    public const int KeyIdMaxLength = 64;

    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid SubjectId { get; set; }
    public BiometricModalityDomain Modality { get; set; }
    public BiometricPositionDomain Position { get; set; }
    public CaptureSourceDomain Source { get; set; }
    public required string Algorithm { get; set; }
    public required byte[] ProtectedData { get; set; }
    public required string KeyId { get; set; }
    public double QualityScore { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public static BiometricTemplate Create(Guid subjectId, BiometricModalityDomain modality, BiometricPositionDomain position, CaptureSourceDomain source,
        string algorithm, byte[] protectedData, string keyId, double quality, DateTimeOffset now)
    {
        if (subjectId == Guid.Empty) throw new DomainValidationExceptionDomain("A subject id is required.");
        if (!ModalityRulesDomain.IsPositionAllowed(modality, position))
            throw new DomainValidationExceptionDomain($"Position '{position}' is not valid for {modality}.");
        if (string.IsNullOrWhiteSpace(algorithm) || algorithm.Length > AlgorithmMaxLength)
            throw new DomainValidationExceptionDomain("The algorithm identifier is missing or too long.");
        if (protectedData is not { Length: > 0 }) throw new DomainValidationExceptionDomain("Protected template data is required.");
        if (string.IsNullOrWhiteSpace(keyId) || keyId.Length > KeyIdMaxLength) throw new DomainValidationExceptionDomain("The key id is missing or too long.");
        if (double.IsNaN(quality) || quality is < 0 or > 100) throw new DomainValidationExceptionDomain("Quality must be between 0 and 100.");
        return new BiometricTemplate
        {
            Id = Guid.CreateVersion7(now),
            SubjectId = subjectId,
            Modality = modality,
            Position = position,
            Source = source,
            Algorithm = algorithm,
            ProtectedData = protectedData,
            KeyId = keyId,
            QualityScore = quality,
            CreatedAt = now,
        };
    }

    public void Rewrap(byte[] protectedData, string keyId)
    {
        if (protectedData is not { Length: > 0 } || string.IsNullOrWhiteSpace(keyId) || keyId.Length > KeyIdMaxLength)
            throw new DomainValidationExceptionDomain("Rewrapped template data and key id are required.");
        ProtectedData = protectedData;
        KeyId = keyId;
    }
}
