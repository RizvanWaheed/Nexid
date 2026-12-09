using Nexid.Bio.Domain;

namespace Nexid.Bio.Options;

/// <summary>Capture and matching policy of a modality service (<c>Nexid:Biometrics:Policy</c>).</summary>
public sealed class ModalityPolicyOptions
{
    public const string Section = "Nexid:Biometrics:Policy";

    public bool Enabled { get; set; } = true;
    public int MaxTemplatesPerPosition { get; set; } = 3;
    public int MaxIdentificationCandidates { get; set; } = 10;
    public bool PreventDuplicateEnrollment { get; set; } = true;
    public int MaxFailedVerifications { get; set; } = 5;
    public TimeSpan LockoutWindow { get; set; } = TimeSpan.FromMinutes(15);
    public double MinQuality { get; set; } = 45;
    public int MinWidth { get; set; } = 200;
    public int MinHeight { get; set; } = 200;
    public bool RequireLivenessForEnrollment { get; set; }
    public bool RequireLivenessForMatching { get; set; }
    public double MinLiveness { get; set; } = 0.80;
    public double? ThresholdOverride { get; set; }
    public CaptureSourceDomain[]? AllowedEnrollmentSources { get; set; }
    public CaptureSourceDomain[]? AllowedMatchSources { get; set; }

    public bool IsEnrollmentSourceAllowed(CaptureSourceDomain source) =>
        AllowedEnrollmentSources is null or { Length: 0 } || AllowedEnrollmentSources.Contains(source);

    public bool IsMatchSourceAllowed(CaptureSourceDomain source) =>
        AllowedMatchSources is null or { Length: 0 } || AllowedMatchSources.Contains(source);
}
