using Nexid.Bio.Images;
using Nexid.Bio.Onnx;

namespace Nexid.Bio.Face.Infrastructure.Engine;

/// <summary>
/// SCRFD face detector with 5-point landmarks (InsightFace export layout: 9 outputs —
/// scores, box distances and keypoints for strides 8/16/32, two anchors per cell).
/// </summary>
internal sealed class ScrfdFaceDetectorEngine(OnnxModelOnnx model, int inputSize, float confidenceThreshold, float nmsThreshold)
{
    private const int AnchorsPerCell = 2;
    private const float Mean = 127.5f;
    private const float Scale = 1f / 128f;
    private static readonly int[] Strides = [8, 16, 32];

    public IReadOnlyList<FaceDetectionEngine> Detect(RgbImage image)
    {
        var size = inputSize;

        // Letterbox: keep aspect ratio, pad right/bottom with black.
        var ratio = Math.Min((float)size / image.Width, (float)size / image.Height);
        var resizedWidth = Math.Max(1, (int)Math.Round(image.Width * ratio));
        var resizedHeight = Math.Max(1, (int)Math.Round(image.Height * ratio));
        var resized = image.Resize(resizedWidth, resizedHeight);

        var plane = size * size;
        var input = new float[3 * plane];
        Array.Fill(input, (0 - Mean) * Scale);
        var px = resized.Pixels;
        for (var y = 0; y < resizedHeight; y++)
        {
            for (var x = 0; x < resizedWidth; x++)
            {
                var s = ((y * resizedWidth) + x) * 3;
                var d = (y * size) + x;
                input[d] = (px[s] - Mean) * Scale;
                input[plane + d] = (px[s + 1] - Mean) * Scale;
                input[(2 * plane) + d] = (px[s + 2] - Mean) * Scale;
            }
        }

        var outputs = model.Run(input, [1, 3, size, size]);
        if (outputs.Count < 9)
        {
            throw new InvalidOperationException($"SCRFD model '{model.Path}' must expose 9 outputs (scores/boxes/keypoints × strides 8,16,32); found {outputs.Count}.");
        }

        var detections = new List<FaceDetectionEngine>();
        for (var level = 0; level < Strides.Length; level++)
        {
            var stride = Strides[level];
            var scores = outputs[level];
            var boxes = outputs[level + 3];
            var keypoints = outputs[level + 6];
            var featureWidth = size / stride;
            var featureHeight = size / stride;
            var count = featureWidth * featureHeight * AnchorsPerCell;

            if (scores.Length < count || boxes.Length < count * 4 || keypoints.Length < count * 10)
            {
                throw new InvalidOperationException($"SCRFD output shape mismatch at stride {stride}. Is the input size ({size}) correct for this model?");
            }

            for (var a = 0; a < count; a++)
            {
                var score = scores[a];
                if (score < confidenceThreshold)
                {
                    continue;
                }

                var cell = a / AnchorsPerCell;
                float cx = (cell % featureWidth) * stride;
                float cy = (cell / featureWidth) * stride;

                var x1 = Math.Clamp((cx - (boxes[a * 4] * stride)) / ratio, 0, image.Width - 1);
                var y1 = Math.Clamp((cy - (boxes[(a * 4) + 1] * stride)) / ratio, 0, image.Height - 1);
                var x2 = Math.Clamp((cx + (boxes[(a * 4) + 2] * stride)) / ratio, 0, image.Width - 1);
                var y2 = Math.Clamp((cy + (boxes[(a * 4) + 3] * stride)) / ratio, 0, image.Height - 1);

                var landmarks = new Point2Engine[5];
                for (var k = 0; k < 5; k++)
                {
                    landmarks[k] = new Point2Engine(
                        (cx + (keypoints[(a * 10) + (2 * k)] * stride)) / ratio,
                        (cy + (keypoints[(a * 10) + (2 * k) + 1] * stride)) / ratio);
                }

                if (x2 > x1 && y2 > y1)
                {
                    detections.Add(new FaceDetectionEngine(x1, y1, x2, y2, score, landmarks));
                }
            }
        }

        return NonMaximumSuppression(detections, nmsThreshold);
    }

    private static List<FaceDetectionEngine> NonMaximumSuppression(List<FaceDetectionEngine> detections, float iouThreshold)
    {
        var ordered = detections.OrderByDescending(d => d.Score).ToList();
        var kept = new List<FaceDetectionEngine>();
        foreach (var candidate in ordered)
        {
            if (kept.All(k => IntersectionOverUnion(k, candidate) <= iouThreshold))
            {
                kept.Add(candidate);
            }
        }

        return kept;
    }

    private static float IntersectionOverUnion(FaceDetectionEngine a, FaceDetectionEngine b)
    {
        var ix1 = Math.Max(a.X1, b.X1);
        var iy1 = Math.Max(a.Y1, b.Y1);
        var ix2 = Math.Min(a.X2, b.X2);
        var iy2 = Math.Min(a.Y2, b.Y2);
        var intersection = Math.Max(0, ix2 - ix1) * Math.Max(0, iy2 - iy1);
        var union = a.Area + b.Area - intersection;
        return union <= 0 ? 0 : intersection / union;
    }
}
