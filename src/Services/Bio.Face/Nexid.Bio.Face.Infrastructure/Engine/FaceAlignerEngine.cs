using Nexid.Bio.Images;

namespace Nexid.Bio.Face.Infrastructure.Engine;

/// <summary>Aligns a face to the canonical ArcFace 112×112 template using its five landmarks.</summary>
public static class FaceAlignerEngine
{
    // Eyes, nose tip, mouth corners — reference positions for a 112×112 ArcFace crop.
    private static readonly Point2Engine[] ArcFaceReference =
    [
        new(38.2946f, 51.6963f),
        new(73.5318f, 51.5014f),
        new(56.0252f, 71.7366f),
        new(41.5493f, 92.3655f),
        new(70.7299f, 92.2041f)
    ];

    public static RgbImage Align(RgbImage source, IReadOnlyList<Point2Engine> landmarks, int size = 112)
    {
        if (landmarks.Count != ArcFaceReference.Length)
        {
            throw new ArgumentException("Five facial landmarks are required.", nameof(landmarks));
        }

        var scale = size / 112f;
        var reference = ArcFaceReference.Select(p => new Point2Engine(p.X * scale, p.Y * scale)).ToArray();
        var transform = SimilarityTransformEngine.Estimate(landmarks, reference);

        var dst = new byte[size * size * 3];
        Span<byte> pixel = stackalloc byte[3];
        for (var v = 0; v < size; v++)
        {
            for (var u = 0; u < size; u++)
            {
                var (sx, sy) = transform.Inverse(u, v);
                source.SampleBilinear(sx, sy, pixel);
                var d = ((v * size) + u) * 3;
                dst[d] = pixel[0];
                dst[d + 1] = pixel[1];
                dst[d + 2] = pixel[2];
            }
        }

        return new RgbImage(size, size, dst);
    }
}
