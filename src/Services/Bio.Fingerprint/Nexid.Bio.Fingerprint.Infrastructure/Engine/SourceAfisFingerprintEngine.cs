using Microsoft.Extensions.Options;
using Nexid.Bio.Abstractions;
using Nexid.Bio.Contracts;
using Nexid.Bio.Domain;
using SourceAFIS;

namespace Nexid.Bio.Fingerprint.Infrastructure.Engine;

/// <summary>
/// Minutiae-based fingerprint extraction and matching using SourceAFIS (Apache-2.0).
/// Designed for contact scanner images (dark ridges on light background, ~500 DPI).
/// </summary>
public sealed class SourceAfisFingerprintEngine(IOptions<FingerprintEngineOptionsEngine> options) : IBiometricEngineAbstractions
{
    private readonly FingerprintEngineOptionsEngine _options = options.Value;

    public BiometricModalityDomain Modality => BiometricModalityDomain.Fingerprint;

    public string Algorithm => "sourceafis-3";

    public bool IsAvailable => _options.Enabled;

    public double DefaultThreshold => _options.Threshold;

    public int MinFrames => 1;

    public int MaxFrames => Math.Max(1, _options.MaxFrames);

    public ValueTask<byte[]> ExtractAsync(IReadOnlyList<QualifiedFrameContracts> frames, ExtractionContextContracts context, CancellationToken cancellationToken)
    {
        var best = frames.MaxBy(f => f.Quality)
            ?? throw new BiometricCaptureExceptionDomain(ReasonCodesDomain.QualityInsufficient, "No usable fingerprint image.");

        var image = best.Image;
        var gray = image.ToGrayscale();
        var isCamera = context.Source is CaptureSourceDomain.Camera or CaptureSourceDomain.Video;
        if (isCamera && _options.EqualizeCameraCaptures)
        {
            EqualizeHistogram(gray);
        }

        try
        {
            var fingerprintImage = new FingerprintImage(image.Width, image.Height, gray, new FingerprintImageOptions
            {
                Dpi = isCamera ? _options.CameraDpi : _options.Dpi
            });

            return ValueTask.FromResult(new FingerprintTemplate(fingerprintImage).ToByteArray());
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            throw new BiometricCaptureExceptionDomain(ReasonCodesDomain.ExtractionFailed, $"Fingerprint features could not be extracted from the image {ex.GetType().Name}.");
        }
    }

    public IPreparedTemplateAbstractions Prepare(byte[] template) => new PreparedFingerprint(new FingerprintTemplate(template));

    public IBiometricProbeAbstractions CreateProbe(byte[] template) => new FingerprintProbe(new FingerprintMatcher(new FingerprintTemplate(template)));

    private static void EqualizeHistogram(byte[] gray)
    {
        Span<int> histogram = stackalloc int[256];
        foreach (var value in gray)
        {
            histogram[value]++;
        }

        var cdfMin = 0;
        var cumulative = 0;
        Span<byte> map = stackalloc byte[256];
        for (var i = 0; i < 256; i++)
        {
            cumulative += histogram[i];
            if (cdfMin == 0 && cumulative > 0)
            {
                cdfMin = cumulative;
            }

            var denominator = Math.Max(1, gray.Length - cdfMin);
            map[i] = (byte)Math.Clamp((int)Math.Round((cumulative - cdfMin) * 255.0 / denominator), 0, 255);
        }

        for (var i = 0; i < gray.Length; i++)
        {
            gray[i] = map[gray[i]];
        }
    }

    private sealed class PreparedFingerprint(FingerprintTemplate template) : IPreparedTemplateAbstractions
    {
        public FingerprintTemplate Template { get; } = template;
    }

    private sealed class FingerprintProbe(FingerprintMatcher matcher) : IBiometricProbeAbstractions
    {
        public double Score(IPreparedTemplateAbstractions candidate) => candidate is PreparedFingerprint fingerprint
            ? matcher.Match(fingerprint.Template)
            : throw new ArgumentException($"Unsupported candidate type {candidate.GetType().Name}.", nameof(candidate));
    }
}
