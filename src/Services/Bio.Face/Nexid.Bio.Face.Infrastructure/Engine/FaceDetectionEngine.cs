namespace Nexid.Bio.Face.Infrastructure.Engine;

public sealed record FaceDetectionEngine(float X1, float Y1, float X2, float Y2, float Score, Point2Engine[] Landmarks)
{
    public float Width => X2 - X1;

    public float Height => Y2 - Y1;

    public float Area => Math.Max(0, Width) * Math.Max(0, Height);
}
