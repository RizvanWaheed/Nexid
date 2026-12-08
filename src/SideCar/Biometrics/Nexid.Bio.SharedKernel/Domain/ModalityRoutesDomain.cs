namespace Nexid.Bio.Domain;

/// <summary>The ten modality services. Names here are the module names in <c>ModuleCatalogDeployment</c>.</summary>
public static class ModalityRoutesDomain
{
    /// <summary>The biometric subject registry service (module and container name).</summary>
    public const string SubjectsService = "bio-subjects";

    /// <summary>Every biometric sign-in carries this amr value (Nexid-specific; RFC 8176 has no generic "biometric").</summary>
    public const string BiometricAmr = "bio";

    /// <summary>Prefix of the Session service's factor methods for biometrics (<c>biometric:{slug}</c>).</summary>
    public const string FactorPrefix = "biometric:";

    private static readonly ModalityRouteDomain[] Routes =
    [
        new(BiometricModalityDomain.Face, "face", "bio-face", "bio_face", [BiometricAmr, "face"]),
        new(BiometricModalityDomain.Fingerprint, "fingerprint", "bio-fingerprint", "bio_fingerprint", [BiometricAmr, "fpt"]),
        new(BiometricModalityDomain.PalmPrint, "palm-print", "bio-palm-print", "bio_palmprint", [BiometricAmr]),
        new(BiometricModalityDomain.Iris, "iris", "bio-iris", "bio_iris", [BiometricAmr, "iris"]),
        new(BiometricModalityDomain.Retina, "retina", "bio-retina", "bio_retina", [BiometricAmr, "retina"]),
        new(BiometricModalityDomain.FingerVein, "finger-vein", "bio-finger-vein", "bio_fingervein", [BiometricAmr]),
        new(BiometricModalityDomain.PalmVein, "palm-vein", "bio-palm-vein", "bio_palmvein", [BiometricAmr]),
        new(BiometricModalityDomain.HandGeometry, "hand-geometry", "bio-hand-geometry", "bio_handgeometry", [BiometricAmr]),
        new(BiometricModalityDomain.Ear, "ear", "bio-ear", "bio_ear", [BiometricAmr]),
        new(BiometricModalityDomain.Gait, "gait", "bio-gait", "bio_gait", [BiometricAmr]),
    ];

    public static IReadOnlyList<ModalityRouteDomain> All => Routes;

    /// <summary>Every amr value a biometric factor may assert (the Session service's assertion policy uses this).</summary>
    public static IReadOnlyCollection<string> AllAmr { get; } = Routes.SelectMany(r => r.Amr).Distinct(StringComparer.Ordinal).ToArray();

    public static ModalityRouteDomain For(BiometricModalityDomain modality) =>
        Routes.FirstOrDefault(r => r.Modality == modality) ?? throw new ArgumentOutOfRangeException(nameof(modality), modality, "Unknown modality.");

    public static ModalityRouteDomain? FindBySlug(string? slug) =>
        Routes.FirstOrDefault(r => string.Equals(r.Slug, slug, StringComparison.OrdinalIgnoreCase));
}
