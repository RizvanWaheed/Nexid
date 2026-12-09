using Nexid.Bio.Domain;

namespace Nexid.Bio.Contracts;

/// <summary>Values cryptographically bound to a template (AES-GCM associated data): a template cannot be moved to another tenant, subject, modality, position or algorithm.</summary>
public sealed record TemplateBindingContracts(Guid TenantId, Guid SubjectId, BiometricModalityDomain Modality, BiometricPositionDomain Position, string Algorithm);
