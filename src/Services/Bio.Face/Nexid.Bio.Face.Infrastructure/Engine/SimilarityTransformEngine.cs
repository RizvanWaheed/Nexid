namespace Nexid.Bio.Face.Infrastructure.Engine;

/// <summary>
/// 4-DOF similarity transform (rotation, uniform scale, translation):
/// x' = A·x − B·y + Tx ; y' = B·x + A·y + Ty.
/// </summary>
public readonly record struct SimilarityTransformEngine(double A, double B, double Tx, double Ty)
{
    /// <summary>Closed-form least-squares (Umeyama, no reflection) mapping <paramref name="source"/> onto <paramref name="target"/>.</summary>
    public static SimilarityTransformEngine Estimate(IReadOnlyList<Point2Engine> source, IReadOnlyList<Point2Engine> target)
    {
        if (source.Count != target.Count || source.Count < 2)
        {
            throw new ArgumentException("At least two corresponding points are required.");
        }

        var n = source.Count;
        double msx = 0, msy = 0, mdx = 0, mdy = 0;
        for (var i = 0; i < n; i++)
        {
            msx += source[i].X;
            msy += source[i].Y;
            mdx += target[i].X;
            mdy += target[i].Y;
        }

        msx /= n;
        msy /= n;
        mdx /= n;
        mdy /= n;

        double num1 = 0, num2 = 0, den = 0;
        for (var i = 0; i < n; i++)
        {
            var xs = source[i].X - msx;
            var ys = source[i].Y - msy;
            var xd = target[i].X - mdx;
            var yd = target[i].Y - mdy;
            num1 += (xs * xd) + (ys * yd);
            num2 += (xs * yd) - (ys * xd);
            den += (xs * xs) + (ys * ys);
        }

        if (den < 1e-9)
        {
            throw new ArgumentException("Source points are degenerate.");
        }

        var a = num1 / den;
        var b = num2 / den;
        return new SimilarityTransformEngine(a, b, mdx - ((a * msx) - (b * msy)), mdy - ((b * msx) + (a * msy)));
    }

    public (double X, double Y) Apply(double x, double y) => ((A * x) - (B * y) + Tx, (B * x) + (A * y) + Ty);

    public (double X, double Y) Inverse(double x, double y)
    {
        var det = (A * A) + (B * B);
        var u = x - Tx;
        var v = y - Ty;
        return (((A * u) + (B * v)) / det, ((-B * u) + (A * v)) / det);
    }
}
