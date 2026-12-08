namespace Nexid.Bio.Engines;

/// <summary>
/// Configuration for a model-driven modality (iris, retina, palm print, vein, hand geometry, ear, gait).
/// Bound from <c>Nexid:Biometrics:Engine</c> in the owning modality service.
/// </summary>
public sealed class EmbeddingEngineOptionsEngines
{
    public string? ModelPath { get; set; }

    /// <summary>Stored with templates — change it whenever the model changes.</summary>
    public string? Algorithm { get; set; }

    public int InputWidth { get; set; } = 224;

    public int InputHeight { get; set; } = 224;

    public bool Grayscale { get; set; }

    public bool Bgr { get; set; }

    /// <summary>Center-crop to a square before resizing (preserves aspect ratio).</summary>
    public bool CenterCropSquare { get; set; } = true;

    public float PixelScale { get; set; } = 1f / 255f;

    /// <summary>Per-channel mean after scaling. Defaults: ImageNet (RGB) or 0.5 (grayscale).</summary>
    public float[]? Mean { get; set; }

    public float[]? Std { get; set; }

    /// <summary>Cosine-similarity decision threshold — calibrate per model and population.</summary>
    public double Threshold { get; set; } = 0.5;

    public FrameAggregationEngines Aggregation { get; set; } = FrameAggregationEngines.Best;

    public int MinFrames { get; set; } = 1;

    public int MaxFrames { get; set; } = 3;

    public int IntraOpThreads { get; set; }
}
