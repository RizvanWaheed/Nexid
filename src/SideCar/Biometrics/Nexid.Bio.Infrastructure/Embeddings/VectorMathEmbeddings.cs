using System.Numerics;
using Nexid.Bio.Domain;

namespace Nexid.Bio.Embeddings;

public static class VectorMathEmbeddings
{
    public static float Dot(ReadOnlySpan<float> a, ReadOnlySpan<float> b)
    {
        if (a.Length != b.Length)
        {
            throw new ArgumentException("Vectors must have the same dimension.");
        }

        var i = 0;
        var acc = Vector<float>.Zero;
        if (Vector.IsHardwareAccelerated)
        {
            for (; i <= a.Length - Vector<float>.Count; i += Vector<float>.Count)
            {
                acc += new Vector<float>(a[i..]) * new Vector<float>(b[i..]);
            }
        }

        var sum = Vector.Dot(acc, Vector<float>.One);
        for (; i < a.Length; i++)
        {
            sum += a[i] * b[i];
        }

        return sum;
    }

    public static void NormalizeInPlace(Span<float> vector)
    {
        var norm = MathF.Sqrt(Dot(vector, vector));
        if (norm <= 1e-12f || float.IsNaN(norm))
        {
            throw new BiometricCaptureExceptionDomain(ReasonCodesDomain.ExtractionFailed, "Feature extraction produced a degenerate vector.");
        }

        for (var i = 0; i < vector.Length; i++)
        {
            vector[i] /= norm;
        }
    }

    /// <summary>Element-wise mean of L2-normalised vectors, re-normalised.</summary>
    public static float[] MeanNormalized(IReadOnlyList<float[]> vectors)
    {
        if (vectors.Count == 0)
        {
            throw new ArgumentException("At least one vector is required.", nameof(vectors));
        }

        var mean = new float[vectors[0].Length];
        foreach (var v in vectors)
        {
            if (v.Length != mean.Length)
            {
                throw new ArgumentException("Vectors must have the same dimension.");
            }

            for (var i = 0; i < mean.Length; i++)
            {
                mean[i] += v[i];
            }
        }

        NormalizeInPlace(mean);
        return mean;
    }
}
