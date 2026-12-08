using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Domain;

/// <summary>Operations recorded in a modality service's operation log (used for lockout and reporting).</summary>
[WireName("BiometricOperationKind")]
public enum BiometricOperationKindDomain
{
    Enrollment = 1,
    Verification = 2,
    Identification = 3,
    TemplateDeleted = 4,
    SubjectErased = 5,
    KeyRotation = 6,
}
