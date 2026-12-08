using Nexid.Bio.Domain;
using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Contracts;

/// <summary>What a modality service accepts: frames, positions, quality and liveness rules.</summary>
[WireName("ModalityCapabilities")]
public sealed record CapabilitiesViewContracts(
    BiometricModalityDomain Modality,
    BiometricCategoryDomain Category,
    string Slug,
    bool Enabled,
    bool Available,
    string? Algorithm,
    double? Threshold,
    int MinFrames,
    int MaxFrames,
    bool LivenessAvailable,
    bool LivenessRequiredForEnrollment,
    bool LivenessRequiredForMatching,
    bool RequiresPosition,
    IReadOnlyList<BiometricPositionDomain> AllowedPositions,
    double MinQuality,
    int MinWidth,
    int MinHeight)
{
    /// <summary>Placeholder for a modality whose service is not deployed or does not answer.</summary>
    public static CapabilitiesViewContracts Unavailable(ModalityRouteDomain route) => new(route.Modality, ModalityRulesDomain.Category(route.Modality), route.Slug,
        false, false, null, null, 1, 1, false, false, false, ModalityRulesDomain.RequiresPosition(route.Modality),
        ModalityRulesDomain.AllowedPositions(route.Modality), 0, 0, 0);
}
