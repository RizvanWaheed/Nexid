using Nexid.Bio.Embeddings;

namespace Nexid.Bio.Tests.Embeddings;

public sealed class EmbeddingTestsEmbeddings
{
    [Fact]
    public void The_codec_roundtrips()
    {
        float[] vector = [0.1f, -0.2f, 0.3f, 0.4f, 0.5f];
        Assert.Equal(vector, EmbeddingCodecEmbeddings.Decode(EmbeddingCodecEmbeddings.Encode(vector)));
    }

    [Fact]
    public void The_codec_rejects_foreign_data() =>
        Assert.Throws<InvalidDataException>(() => EmbeddingCodecEmbeddings.Decode(new byte[16]));

    [Fact]
    public void Identical_normalised_vectors_score_one()
    {
        var v = Enumerable.Range(1, 37).Select(i => (float)i).ToArray();
        VectorMathEmbeddings.NormalizeInPlace(v);
        Assert.Equal(1.0, new EmbeddingProbeEmbeddings(v).Score(new PreparedEmbedding(v)), 5);
    }

    [Fact]
    public void Orthogonal_vectors_score_zero() =>
        Assert.Equal(0.0, new EmbeddingProbeEmbeddings([1f, 0f, 0f]).Score(new PreparedEmbedding([0f, 1f, 0f])), 6);
}
