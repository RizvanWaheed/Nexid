using Nexid.Bio.Face.Infrastructure.Engine;

namespace Nexid.Bio.Tests.Engine;

/// <summary>Face alignment: the similarity transform fitted to the five landmarks.</summary>
public sealed class GeometryTestsEngine
{
    [Fact]
    public void The_similarity_transform_recovers_scale_and_translation()
    {
        Point2Engine[] source = [new(0, 0), new(10, 0), new(0, 10), new(10, 10), new(5, 5)];
        var target = source.Select(p => new Point2Engine((2 * p.X) + 7, (2 * p.Y) - 3)).ToArray();
        var t = SimilarityTransformEngine.Estimate(source, target);
        Assert.Equal(2, t.A, 6);
        Assert.Equal(0, t.B, 6);
        Assert.Equal(7, t.Tx, 6);
        Assert.Equal(-3, t.Ty, 6);
        var (x, y) = t.Inverse(27, 17);
        Assert.Equal(10, x, 6);
        Assert.Equal(10, y, 6);
    }

    [Fact]
    public void The_similarity_transform_recovers_rotation()
    {
        Point2Engine[] source = [new(1, 0), new(0, 1), new(-1, 0), new(0, -1)];
        Point2Engine[] target = [new(0, 1), new(-1, 0), new(0, -1), new(1, 0)]; // +90°
        var t = SimilarityTransformEngine.Estimate(source, target);
        Assert.Equal(0, t.A, 6);
        Assert.Equal(1, t.B, 6);
    }
}
