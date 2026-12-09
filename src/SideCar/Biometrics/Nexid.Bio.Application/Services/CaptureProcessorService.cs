using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nexid.Bio.Abstractions;
using Nexid.Bio.Contracts;
using Nexid.Bio.Domain;
using Nexid.Bio.Images;
using Nexid.Bio.Options;

namespace Nexid.Bio.Services;

/// <summary>
/// Stages 1–2 of the pipeline: decode → quality gate → liveness (presentation attack detection) → feature extraction.
/// Stage 3 (matching and decision) belongs to the verification and identification handlers.
/// </summary>
public sealed class CaptureProcessorService(
    CurrentModalityService context,
    IBiometricEngineAbstractions engine,
    IImageDecoderAbstractions decoder,
    IQualityAssessorAbstractions qualityAssessor,
    IEnumerable<ILivenessDetectorAbstractions> livenessDetectors,
    IOptions<ModalityPolicyOptions> options,
    ILogger<CaptureProcessorService> logger)
{
    public IBiometricEngineAbstractions Engine => engine;

    public double Threshold => options.Value.ThresholdOverride ?? engine.DefaultThreshold;

    public async Task<CaptureOutcomeContracts> ProcessAsync(CaptureInputContracts input, CapturePurposeContracts purpose, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        var policy = options.Value;
        if (!policy.Enabled)
            throw new BiometricUnavailableExceptionDomain(ReasonCodesDomain.ModalityUnavailable, $"{context.Modality} is disabled by policy.");
        if (!engine.IsAvailable)
            throw new BiometricUnavailableExceptionDomain(ReasonCodesDomain.ModalityUnavailable, $"The {context.Modality} engine is not configured on this service.");
        Validate(input, purpose, policy);

        var frames = new List<QualifiedFrameContracts>(input.Images.Count);
        QualityReportContracts? best = null;
        foreach (var encoded in input.Images)
        {
            ct.ThrowIfCancellationRequested();
            RgbImage image;
            try
            {
                image = decoder.Decode(encoded);
            }
            catch (BiometricCaptureExceptionDomain ex)
            {
                return Reject(best?.Score ?? 0, ex.Code, ex.Message, null);
            }
            var report = qualityAssessor.Assess(context.Modality, image);
            if (best is null || report.Score > best.Score) best = report;
            if (IsAcceptable(report, policy)) frames.Add(new QualifiedFrameContracts(image, report.Score));
        }

        if (frames.Count < engine.MinFrames)
            return Reject(best?.Score ?? 0, ReasonCodesDomain.QualityInsufficient, DescribeQuality(best, policy, frames.Count, engine.MinFrames), null);

        var quality = Math.Round(frames.Average(f => f.Quality), 2);
        LivenessResultContracts? liveness = null;
        var livenessRequired = purpose == CapturePurposeContracts.Enrollment ? policy.RequireLivenessForEnrollment : policy.RequireLivenessForMatching;
        var detector = livenessDetectors.FirstOrDefault(d => d.Supports(context.Modality));
        if (livenessRequired && detector is null)
            throw new BiometricUnavailableExceptionDomain(ReasonCodesDomain.LivenessUnavailable, $"Liveness detection is required for {context.Modality} but no detector is configured.");

        if (detector is not null)
        {
            try
            {
                liveness = await detector.EvaluateAsync(context.Modality, frames, ct);
            }
            catch (BiometricCaptureExceptionDomain ex) when (livenessRequired)
            {
                return Reject(quality, ex.Code, ex.Message, null);
            }
            catch (BiometricCaptureExceptionDomain ex)
            {
                logger.LogDebug(ex, "Optional liveness evaluation skipped");
            }
            if (livenessRequired && liveness is not null && (!liveness.IsLive || liveness.Score < policy.MinLiveness))
            {
                logger.LogWarning("Liveness check failed ({Purpose}): score {Score:F3}", purpose, liveness.Score);
                return Reject(quality, ReasonCodesDomain.LivenessFailed, liveness.Reason ?? "Presentation attack suspected: the liveness check failed.", liveness);
            }
        }

        byte[] template;
        try
        {
            template = await engine.ExtractAsync(frames, new ExtractionContextContracts(input.Position, input.Source), ct);
        }
        catch (BiometricCaptureExceptionDomain ex)
        {
            return Reject(quality, ex.Code, ex.Message, liveness);
        }
        return new CaptureOutcomeContracts { Threshold = Threshold, Template = template, Quality = quality, Liveness = liveness };
    }

    private void Validate(CaptureInputContracts input, CapturePurposeContracts purpose, ModalityPolicyOptions policy)
    {
        if (input.Modality != context.Modality)
            throw new BiometricRequestExceptionDomain(ReasonCodesDomain.ModalityMismatch, $"This service handles {context.Modality}, not {input.Modality}.");
        if (!ModalityRulesDomain.IsPositionAllowed(input.Modality, input.Position))
            throw new BiometricRequestExceptionDomain(ReasonCodesDomain.PositionInvalid,
                $"Position '{input.Position}' is not valid for {input.Modality}. Allowed: {string.Join(", ", ModalityRulesDomain.AllowedPositions(input.Modality))}.");
        if (input.Images.Count < engine.MinFrames || input.Images.Count > engine.MaxFrames)
            throw new BiometricRequestExceptionDomain(ReasonCodesDomain.FrameCountInvalid,
                $"{input.Modality} requires between {engine.MinFrames} and {engine.MaxFrames} image(s); received {input.Images.Count}.");
        var sourceAllowed = purpose == CapturePurposeContracts.Enrollment ? policy.IsEnrollmentSourceAllowed(input.Source) : policy.IsMatchSourceAllowed(input.Source);
        if (!sourceAllowed)
            throw new BiometricRequestExceptionDomain(ReasonCodesDomain.SourceNotAllowed,
                $"Capture source '{input.Source}' is not allowed for {input.Modality} {purpose.ToString().ToLowerInvariant()}.");
    }

    private static bool IsAcceptable(QualityReportContracts report, ModalityPolicyOptions policy) =>
        report.Issues.Count == 0 && report.Score >= policy.MinQuality && report.Width >= policy.MinWidth && report.Height >= policy.MinHeight;

    private static string DescribeQuality(QualityReportContracts? best, ModalityPolicyOptions policy, int accepted, int required)
    {
        if (best is null) return "No usable images were provided.";
        var problems = new List<string>(best.Issues.Select(i => i.Replace('_', ' ')));
        if (best.Width < policy.MinWidth || best.Height < policy.MinHeight)
            problems.Add($"resolution {best.Width}x{best.Height} below {policy.MinWidth}x{policy.MinHeight}");
        if (best.Score < policy.MinQuality) problems.Add($"quality {best.Score:F0} below {policy.MinQuality:F0}");
        var detail = problems.Count > 0 ? string.Join(", ", problems) : "insufficient usable frames";
        return $"Capture quality insufficient ({accepted}/{required} usable frame(s)): {detail}. Improve lighting, focus and positioning, then retry.";
    }

    private CaptureOutcomeContracts Reject(double quality, string code, string reason, LivenessResultContracts? liveness) => new()
    {
        Threshold = Threshold,
        Quality = Math.Round(quality, 2),
        Liveness = liveness,
        RejectionCode = code,
        RejectionReason = reason,
    };
}
