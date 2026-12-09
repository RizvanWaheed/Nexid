using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Domain;

/// <summary>Lifecycle of a biometric subject. Suspended subjects cannot enroll or match.</summary>
[WireName("BiometricSubjectStatus")]
public enum BiometricSubjectStatusDomain
{
    Active = 1,
    Suspended = 2,
}
