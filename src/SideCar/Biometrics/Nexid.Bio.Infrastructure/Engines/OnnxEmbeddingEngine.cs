using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.ML.OnnxRuntime;
using Nexid.Bio.Abstractions;
using Nexid.Bio.Contracts;
using Nexid.Bio.Domain;
using Nexid.Bio.Embeddings;
using Nexid.Bio.Images;
using Nexid.Bio.Onnx;

namespace Nexid.Bio.Engines;

/// <summary>
/// Generic embedding engine: preprocess → ONNX model → L2-normalised vector → cosine matching.
/// Any trait for which you have (or train) a metric-learning model plugs in through configuration only.
/// </summary>
internal sealed class OnnxEmbeddingEngine : IBiometricEngineAbstractions, IDisposable
{
    private static readonly float[] ImageNetMean = [0.485f, 0.456f, 0.406f];
    private static readonly float[] ImageNetStd = [0.229f, 0.224f, 0.225f];

    private readonly EmbeddingEngineOptionsEngines _options;
    private readonly OnnxModelOnnx? _model;
    private readonly float[] _mean;
    private readonly float[] _std;

    public OnnxEmbeddingEngine(BiometricModalityDomain modality, EmbeddingEngineOptionsEngines options, IHostEnvironment environment, ILogger<OnnxEmbeddingEngine> logger)
    {
        Modality = modality;
        _options = options;
        Algorithm = string.IsNullOrWhiteSpace(options.Algorithm) ? $"{modality.ToString().ToLowerInvariant()}-onnx-v1" : options.Algorithm;

        var channels = options.Grayscale ? 1 : 3;
        _mean = options.Mean is { Length: > 0 } m ? m : options.Grayscale ? [0.5f] : ImageNetMean;
        _std = options.Std is { Length: > 0 } s ? s : options.Grayscale ? [0.5f] : ImageNetStd;
        if (_mean.Length != channels || _std.Length != channels || _std.Any(v => v <= 0))
        {
            throw new InvalidOperationException($"{modality} engine: Mean/Std must have {channels} positive value(s).");
        }

        if (options.MinFrames < 1 || options.MaxFrames < options.MinFrames)
        {
            throw new InvalidOperationException($"{modality} engine: MinFrames/MaxFrames are invalid.");
        }

        var path = ModelPathsOnnx.Resolve(options.ModelPath, environment);
        if (path is null)
        {
            logger.LogWarning("{Modality} engine disabled: ModelPath not configured", modality);
            return;
        }

        try
        {
            _model = new OnnxModelOnnx(path, options.IntraOpThreads);
            IsAvailable = true;
        }
        catch (Exception ex) when (ex is FileNotFoundException or OnnxRuntimeException)
        {
            logger.LogError(ex, "{Modality} engine disabled: failed to load {Path}", modality, path);
        }
    }

    public BiometricModalityDomain Modality { get; }

    public string Algorithm { get; }

    public bool IsAvailable { get; }

    public double DefaultThreshold => _options.Threshold;

    public int MinFrames => _options.MinFrames;

    public int MaxFrames => _options.MaxFrames;

    public ValueTask<byte[]> ExtractAsync(IReadOnlyList<QualifiedFrameContracts> frames, ExtractionContextContracts context, CancellationToken cancellationToken)
    {
        if (!IsAvailable || _model is null)
        {
            throw new BiometricUnavailableExceptionDomain(ReasonCodesDomain.ModalityUnavailable, $"{Modality} engine is not available.");
        }

        IReadOnlyList<QualifiedFrameContracts> selected = _options.Aggregation == FrameAggregationEngines.Best
            ? [frames.MaxBy(f => f.Quality)!]
            : frames;

        var embeddings = new List<float[]>(selected.Count);
        foreach (var frame in selected)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var output = _model.Run(Preprocess(frame.Image, out var shape), shape)[0];
            VectorMathEmbeddings.NormalizeInPlace(output);
            embeddings.Add(output);
        }

        return ValueTask.FromResult(EmbeddingCodecEmbeddings.Encode(VectorMathEmbeddings.MeanNormalized(embeddings)));
    }

    public IPreparedTemplateAbstractions Prepare(byte[] template) => new PreparedEmbedding(EmbeddingCodecEmbeddings.Decode(template));

    public IBiometricProbeAbstractions CreateProbe(byte[] template) => new EmbeddingProbeEmbeddings(EmbeddingCodecEmbeddings.Decode(template));

    public void Dispose() => _model?.Dispose();

    private float[] Preprocess(RgbImage image, out long[] shape)
    {
        var source = image;
        if (_options.CenterCropSquare && image.Width != image.Height)
        {
            var side = Math.Min(image.Width, image.Height);
            source = image.Crop((image.Width - side) / 2, (image.Height - side) / 2, side, side);
        }

        int width = _options.InputWidth, height = _options.InputHeight;
        var resized = source.Resize(width, height);
        var plane = width * height;
        var px = resized.Pixels;
        var scale = _options.PixelScale;

        if (_options.Grayscale)
        {
            var input = new float[plane];
            for (int i = 0, p = 0; i < plane; i++, p += 3)
            {
                var luma = ((0.299f * px[p]) + (0.587f * px[p + 1]) + (0.114f * px[p + 2])) * scale;
                input[i] = (luma - _mean[0]) / _std[0];
            }

            shape = [1, 1, height, width];
            return input;
        }

        var rgb = new float[3 * plane];
        for (int i = 0, p = 0; i < plane; i++, p += 3)
        {
            for (var c = 0; c < 3; c++)
            {
                var sourceChannel = _options.Bgr ? 2 - c : c;
                rgb[(c * plane) + i] = ((px[p + sourceChannel] * scale) - _mean[c]) / _std[c];
            }
        }

        shape = [1, 3, height, width];
        return rgb;
    }
}
