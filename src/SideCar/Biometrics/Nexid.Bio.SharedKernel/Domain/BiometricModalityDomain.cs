using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Domain;

/// <summary>A biometric modality; each one is served by its own microservice (bio-{slug}).</summary>
[WireName("BiometricModality")]
public enum BiometricModalityDomain
{
    Face = 1,
    Fingerprint = 2,
    PalmPrint = 3,
    Iris = 4,
    Retina = 5,
    FingerVein = 6,
    PalmVein = 7,
    HandGeometry = 8,
    Ear = 9,
    Gait = 10,
}
