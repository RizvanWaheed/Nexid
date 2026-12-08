using System.Numerics;
using Nexid.Bio.Abstractions;

namespace Nexid.Bio.Embeddings;

/// <summary>Cosine similarity over L2-normalised embeddings (range −1..1).</summary>
public sealed class EmbeddingProbeEmbeddings(float[] probe) : IBiometricProbeAbstractions
{
    public double Score(IPreparedTemplateAbstractions candidate) => candidate switch
    {
        PreparedEmbedding e when e.Vector.Length == probe.Length => VectorMathEmbeddings.Dot(probe, e.Vector),
        PreparedEmbedding => throw new InvalidOperationException("Embedding dimensions differ; templates were produced by different models."),
        _ => throw new ArgumentException($"Unsupported candidate type {candidate.GetType().Name}.", nameof(candidate))
    };
}
