namespace Nexid.Bio.Engines;

public enum FrameAggregationEngines
{
    /// <summary>Use the highest-quality frame (single-sample traits).</summary>
    Best,

    /// <summary>Average per-frame embeddings (multi-frame traits such as gait).</summary>
    Mean
}
