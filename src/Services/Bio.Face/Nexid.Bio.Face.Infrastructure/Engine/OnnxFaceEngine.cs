using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.ML.OnnxRuntime;
using Nexid.Bio.Abstractions;
using Nexid.Bio.Contracts;
using Nexid.Bio.Domain;
using Nexid.Bio.Embeddings;
using Nexid.Bio.Images;
using Nexid.Bio.Onnx;

namespace Nexid.Bio.Face.Infrastructure.Engine;

/// <summary>
/// Face pipeline: SCRFD detection + 5-point landmarks → similarity alignment to 112×112 →
/// ArcFace embedding (L2-normalised, averaged across frames). Also provides passive liveness (PAD).
/// </summary>
public sealed class OnnxFaceEngine : IBiometricEngineAbstractions, ILivenessDetectorAbstractions, IDisposable
{
    private const int AlignedSize = 112;

    private readonly FaceEngineOptionsEngine _options;
    private readonly ILogger<OnnxFaceEngine> _logger;
    private readonly OnnxModelOnnx? _detectorModel;
    private readonly OnnxModelOnnx? _recognizerModel;
    private readonly OnnxModelOnnx? _livenessModel;
    private readonly ScrfdFaceDetectorEngine? _detector;
    private int _disposed;

    public OnnxFaceEngine(IOptions<FaceEngineOptionsEngine> options, IHostEnvironment environment, ILogger<OnnxFaceEngine> logger)
    {
        _options = options.Value;
        _logger = logger;

        var detectorPath = ModelPathsOnnx.Resolve(_options.DetectorModelPath, environment);
        var recognizerPath = ModelPathsOnnx.Resolve(_options.RecognizerModelPath, environment);
        if (detectorPath is null || recognizerPath is null)
        {
            logger.LogWarning("Face engine disabled: DetectorModelPath and RecognizerModelPath must be configured under {Section}", FaceEngineOptionsEngine.SectionName);
            return;
        }

        try
        {
            _detectorModel = new OnnxModelOnnx(detectorPath, _options.IntraOpThreads);
            _recognizerModel = new OnnxModelOnnx(recognizerPath, _options.IntraOpThreads);
            _detector = new ScrfdFaceDetectorEngine(_detectorModel, _options.DetectorInputSize, _options.DetectionConfidence, _options.NmsThreshold);
            IsAvailable = true;
        }
        catch (Exception ex) when (ex is FileNotFoundException or OnnxRuntimeException)
        {
            logger.LogError(ex, "Face engine disabled: failed to load models");
            _detectorModel?.Dispose();
            _recognizerModel?.Dispose();
            _detectorModel = null;
            _recognizerModel = null;
            _detector = null;
            return;
        }

        var livenessPath = ModelPathsOnnx.Resolve(_options.LivenessModelPath, environment);
        if (livenessPath is null)
        {
            logger.LogWarning("Face liveness (PAD) disabled: LivenessModelPath not configured");
            return;
        }

        try
        {
            _livenessModel = new OnnxModelOnnx(livenessPath, _options.IntraOpThreads);
        }
        catch (Exception ex) when (ex is FileNotFoundException or OnnxRuntimeException)
        {
            logger.LogError(ex, "Face liveness (PAD) disabled: failed to load model");
        }
    }

    public BiometricModalityDomain Modality => BiometricModalityDomain.Face;

    public string Algorithm => _options.RecognizerName;

    public bool IsAvailable { get; }

    public double DefaultThreshold => _options.Threshold;

    public int MinFrames => 1;

    public int MaxFrames => Math.Max(1, _options.MaxFrames);

    public ValueTask<byte[]> ExtractAsync(IReadOnlyList<QualifiedFrameContracts> frames, ExtractionContextContracts context, CancellationToken cancellationToken)
    {
        EnsureAvailable();

        var embeddings = new List<float[]>(frames.Count);
        foreach (var frame in frames)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var face = DetectPrimaryFace(frame.Image);
            var aligned = FaceAlignerEngine.Align(frame.Image, face.Landmarks, AlignedSize);
            var embedding = Embed(aligned);

            // Guards against frame substitution (different people across one capture session).
            if (embeddings.Count > 0 && VectorMathEmbeddings.Dot(embeddings[0], embedding) < _options.MinFrameConsistency)
            {
                throw new BiometricCaptureExceptionDomain("face.inconsistent_frames", "Captured frames do not show the same face. Recapture in one continuous session.");
            }

            embeddings.Add(embedding);
        }

        if (embeddings.Count == 0)
        {
            throw new BiometricCaptureExceptionDomain(ReasonCodesDomain.QualityInsufficient, "No usable face frames.");
        }

        return ValueTask.FromResult(EmbeddingCodecEmbeddings.Encode(VectorMathEmbeddings.MeanNormalized(embeddings)));
    }

    public IPreparedTemplateAbstractions Prepare(byte[] template) => new PreparedEmbedding(EmbeddingCodecEmbeddings.Decode(template));

    public IBiometricProbeAbstractions CreateProbe(byte[] template) => new EmbeddingProbeEmbeddings(EmbeddingCodecEmbeddings.Decode(template));


    public bool Supports(BiometricModalityDomain modality) =>
        modality == BiometricModalityDomain.Face && IsAvailable && _livenessModel is not null;

    public ValueTask<LivenessResultContracts> EvaluateAsync(BiometricModalityDomain modality, IReadOnlyList<QualifiedFrameContracts> frames, CancellationToken cancellationToken)
    {
        if (!Supports(modality) || _livenessModel is null)
        {
            throw new InvalidOperationException("Face liveness model is not available.");
        }

        var size = _options.LivenessInputSize;
        var minimum = double.MaxValue;
        foreach (var frame in frames)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var face = DetectPrimaryFace(frame.Image);
            var crop = CropForLiveness(frame.Image, face).Resize(size, size);

            var plane = size * size;
            var input = new float[3 * plane];
            var px = crop.Pixels;
            for (int i = 0, p = 0; i < plane; i++, p += 3)
            {
                var (c0, c2) = _options.LivenessBgr ? (px[p + 2], px[p]) : (px[p], px[p + 2]);
                input[i] = c0 * _options.LivenessPixelScale;
                input[plane + i] = px[p + 1] * _options.LivenessPixelScale;
                input[(2 * plane) + i] = c2 * _options.LivenessPixelScale;
            }

            var logits = _livenessModel.Run(input, [1, 3, size, size])[0];
            if (_options.LivenessRealClassIndex < 0 || _options.LivenessRealClassIndex >= logits.Length)
            {
                throw new InvalidOperationException($"LivenessRealClassIndex {_options.LivenessRealClassIndex} is outside the model's {logits.Length} outputs.");
            }

            var probabilities = _options.LivenessApplySoftmax ? Softmax(logits) : logits;
            minimum = Math.Min(minimum, probabilities[_options.LivenessRealClassIndex]);
        }

        var score = Math.Round(minimum == double.MaxValue ? 0 : minimum, 4);
        var isLive = score >= _options.LivenessThreshold;
        _logger.LogDebug("Face liveness score {Score:F4} over {Frames} frame(s)", score, frames.Count);

        return ValueTask.FromResult(new LivenessResultContracts(
            score,
            isLive,
            "passive-minifasnet",
            isLive ? null : "Possible presentation attack (printed photo, screen replay or mask). Use a live camera capture."));
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _detectorModel?.Dispose();
        _recognizerModel?.Dispose();
        _livenessModel?.Dispose();
    }


    private FaceDetectionEngine DetectPrimaryFace(RgbImage image)
    {
        var faces = _detector!.Detect(image);
        if (faces.Count == 0)
        {
            throw new BiometricCaptureExceptionDomain("face.not_detected", "No face detected. Face the camera directly in good, even lighting.");
        }

        var primary = faces.MaxBy(f => f.Area)!;
        if (faces.Any(f => !ReferenceEquals(f, primary) && f.Area >= primary.Area * 0.5f))
        {
            throw new BiometricCaptureExceptionDomain("face.multiple_detected", "More than one face is in view. Only the subject should be visible.");
        }

        if (primary.Width < image.Width * _options.MinFaceWidthRatio)
        {
            throw new BiometricCaptureExceptionDomain("face.too_small", "Face is too far from the camera. Move closer.");
        }

        return primary;
    }

    private float[] Embed(RgbImage aligned)
    {
        const int size = AlignedSize;
        const int plane = size * size;
        var input = new float[3 * plane];
        var px = aligned.Pixels;
        for (int i = 0, p = 0; i < plane; i++, p += 3)
        {
            input[i] = (px[p] - 127.5f) / 127.5f;
            input[plane + i] = (px[p + 1] - 127.5f) / 127.5f;
            input[(2 * plane) + i] = (px[p + 2] - 127.5f) / 127.5f;
        }

        var output = _recognizerModel!.Run(input, [1, 3, size, size])[0];
        VectorMathEmbeddings.NormalizeInPlace(output);
        return output;
    }

    /// <summary>Context crop around the face (scale × box), shifted to stay inside the image.</summary>
    private RgbImage CropForLiveness(RgbImage image, FaceDetectionEngine face)
    {
        double boxWidth = Math.Max(1, face.Width);
        double boxHeight = Math.Max(1, face.Height);
        var scale = Math.Min(_options.LivenessCropScale, Math.Min((image.Height - 1) / boxHeight, (image.Width - 1) / boxWidth));

        var newWidth = boxWidth * scale;
        var newHeight = boxHeight * scale;
        var centerX = face.X1 + (boxWidth / 2);
        var centerY = face.Y1 + (boxHeight / 2);

        var left = centerX - (newWidth / 2);
        var top = centerY - (newHeight / 2);
        var right = centerX + (newWidth / 2);
        var bottom = centerY + (newHeight / 2);

        if (left < 0)
        {
            right -= left;
            left = 0;
        }

        if (top < 0)
        {
            bottom -= top;
            top = 0;
        }

        if (right > image.Width - 1)
        {
            left -= right - (image.Width - 1);
            right = image.Width - 1;
        }

        if (bottom > image.Height - 1)
        {
            top -= bottom - (image.Height - 1);
            bottom = image.Height - 1;
        }

        return image.Crop(
            (int)Math.Max(0, left),
            (int)Math.Max(0, top),
            Math.Max(1, (int)(right - left + 1)),
            Math.Max(1, (int)(bottom - top + 1)));
    }

    private static float[] Softmax(float[] logits)
    {
        var max = logits.Max();
        var exps = logits.Select(l => MathF.Exp(l - max)).ToArray();
        var sum = exps.Sum();
        return exps.Select(e => e / sum).ToArray();
    }

    private void EnsureAvailable()
    {
        if (!IsAvailable || _detector is null || _recognizerModel is null)
        {
            throw new BiometricUnavailableExceptionDomain(ReasonCodesDomain.ModalityUnavailable, "Face engine is not available.");
        }
    }
}
