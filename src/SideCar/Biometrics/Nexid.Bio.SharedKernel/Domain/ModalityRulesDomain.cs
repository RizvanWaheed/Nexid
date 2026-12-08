namespace Nexid.Bio.Domain;

/// <summary>Capture rules that do not depend on configuration: allowed positions and category per modality.</summary>
public static class ModalityRulesDomain
{
    private static readonly BiometricPositionDomain[] Fingers =
    [
        BiometricPositionDomain.RightThumb, BiometricPositionDomain.RightIndex, BiometricPositionDomain.RightMiddle,
        BiometricPositionDomain.RightRing, BiometricPositionDomain.RightLittle,
        BiometricPositionDomain.LeftThumb, BiometricPositionDomain.LeftIndex, BiometricPositionDomain.LeftMiddle,
        BiometricPositionDomain.LeftRing, BiometricPositionDomain.LeftLittle,
    ];

    private static readonly BiometricPositionDomain[] Eyes = [BiometricPositionDomain.LeftEye, BiometricPositionDomain.RightEye];
    private static readonly BiometricPositionDomain[] Hands = [BiometricPositionDomain.LeftHand, BiometricPositionDomain.RightHand];
    private static readonly BiometricPositionDomain[] Ears = [BiometricPositionDomain.LeftEar, BiometricPositionDomain.RightEar];
    private static readonly BiometricPositionDomain[] None = [BiometricPositionDomain.Unspecified];

    public static IReadOnlyList<BiometricPositionDomain> AllowedPositions(BiometricModalityDomain modality) => modality switch
    {
        BiometricModalityDomain.Fingerprint or BiometricModalityDomain.FingerVein => Fingers,
        BiometricModalityDomain.Iris or BiometricModalityDomain.Retina => Eyes,
        BiometricModalityDomain.PalmPrint or BiometricModalityDomain.PalmVein or BiometricModalityDomain.HandGeometry => Hands,
        BiometricModalityDomain.Ear => Ears,
        _ => None,
    };

    public static bool RequiresPosition(BiometricModalityDomain modality) =>
        !AllowedPositions(modality).Contains(BiometricPositionDomain.Unspecified);

    public static bool IsPositionAllowed(BiometricModalityDomain modality, BiometricPositionDomain position) =>
        AllowedPositions(modality).Contains(position);

    public static BiometricCategoryDomain Category(BiometricModalityDomain modality) =>
        modality == BiometricModalityDomain.Gait ? BiometricCategoryDomain.Behavioral : BiometricCategoryDomain.Physiological;
}
