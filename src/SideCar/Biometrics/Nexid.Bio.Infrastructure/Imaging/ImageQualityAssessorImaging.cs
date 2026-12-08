using Nexid.Bio.Abstractions;
using Nexid.Bio.Contracts;
using Nexid.Bio.Domain;
using Nexid.Bio.Images;

namespace Nexid.Bio.Imaging;

/// <summary>
/// Modality-aware, model-free image quality assessment: exposure, contrast, focus (variance of Laplacian)
/// and clipping. Produces a 0–100 score plus hard issues that reject a frame regardless of score.
/// For fingerprints, NFIQ 2 is the standard metric; plug in a vendor NFIQ 2 implementation if available.
/// </summary>
public sealed class ImageQualityAssessorImaging : IQualityAssessorAbstractions
{
    private const int AnalysisMaxSide = 640;

    public QualityReportContracts Assess(BiometricModalityDomain modality, RgbImage image)
    {
        ArgumentNullException.ThrowIfNull(image);
        var profile = ProfileFor(modality);

        var analysis = Downscale(image);
        var gray = analysis.ToGrayscale();
        int w = analysis.Width, h = analysis.Height, n = gray.Length;

        double sum = 0, sumSq = 0;
        var clipped = 0;
        foreach (var p in gray)
        {
            sum += p;
            sumSq += p * p;
            if (p <= 5 || p >= 250)
            {
                clipped++;
            }
        }

        var mean = sum / n;
        var std = Math.Sqrt(Math.Max(0, (sumSq / n) - (mean * mean)));

        double lapSum = 0, lapSq = 0;
        var lapCount = 0;
        for (var y = 1; y < h - 1; y++)
        {
            var row = y * w;
            for (var x = 1; x < w - 1; x++)
            {
                var i = row + x;
                double lap = gray[i - 1] + gray[i + 1] + gray[i - w] + gray[i + w] - (4.0 * gray[i]);
                lapSum += lap;
                lapSq += lap * lap;
                lapCount++;
            }
        }

        var lapVariance = lapCount > 0 ? Math.Max(0, (lapSq / lapCount) - Math.Pow(lapSum / lapCount, 2)) : 0;

        var brightness = mean / 255.0;
        var contrast = Math.Min(1, std / 64.0);
        var sharpness = Math.Min(1, lapVariance / profile.SharpnessReference);
        var clipping = (double)clipped / n;
        var brightnessScore = Math.Max(0, 1 - (Math.Abs(brightness - profile.TargetBrightness) / Math.Max(profile.TargetBrightness, 1 - profile.TargetBrightness)));
        var clippingScore = profile.PenalizeClipping ? 1 - Math.Min(1, clipping / 0.5) : 1;

        var score = 100 * ((0.40 * sharpness) + (0.25 * contrast) + (0.20 * brightnessScore) + (0.15 * clippingScore));

        var issues = new List<string>();
        if (brightness < 0.12)
        {
            issues.Add("too_dark");
        }
        else if (brightness > 0.92)
        {
            issues.Add("too_bright");
        }

        if (sharpness < 0.12)
        {
            issues.Add("blurry");
        }

        if (contrast < 0.10)
        {
            issues.Add("low_contrast");
        }

        if (profile.PenalizeClipping && clipping > 0.45)
        {
            issues.Add("exposure_clipped");
        }

        return new QualityReportContracts(
            Math.Round(Math.Clamp(score, 0, 100), 2),
            Math.Round(brightness, 4),
            Math.Round(contrast, 4),
            Math.Round(sharpness, 4),
            Math.Round(clipping, 4),
            image.Width,
            image.Height,
            issues);
    }

    private static RgbImage Downscale(RgbImage image)
    {
        var longest = Math.Max(image.Width, image.Height);
        if (longest <= AnalysisMaxSide)
        {
            return image;
        }

        var scale = (double)AnalysisMaxSide / longest;
        return image.Resize(Math.Max(3, (int)(image.Width * scale)), Math.Max(3, (int)(image.Height * scale)));
    }

    private static QualityProfile ProfileFor(BiometricModalityDomain modality) => modality switch
    {
        // Contact scanners produce white backgrounds; clipping is expected.
        BiometricModalityDomain.Fingerprint or BiometricModalityDomain.PalmPrint => new(0.55, 400, PenalizeClipping: false),
        // Near-infrared captures are typically darker.
        BiometricModalityDomain.Iris or BiometricModalityDomain.Retina => new(0.40, 150, PenalizeClipping: true),
        BiometricModalityDomain.FingerVein or BiometricModalityDomain.PalmVein => new(0.40, 60, PenalizeClipping: false),
        BiometricModalityDomain.Gait => new(0.50, 60, PenalizeClipping: true),
        _ => new(0.50, 150, PenalizeClipping: true)
    };

    private readonly record struct QualityProfile(double TargetBrightness, double SharpnessReference, bool PenalizeClipping);
}
