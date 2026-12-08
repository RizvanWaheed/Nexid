using System.Numerics;
using Nexid.Bio.Abstractions;

namespace Nexid.Bio.Embeddings;

public sealed class PreparedEmbedding(float[] vector) : IPreparedTemplateAbstractions
{
    public float[] Vector { get; } = vector;
}
