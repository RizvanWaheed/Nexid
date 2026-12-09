namespace Nexid.Bio.Face.Infrastructure.Engine;

public sealed class FaceEngineOptionsEngine
{
    public const string SectionName = "Nexid:Biometrics:Engine";

    /// <summary>SCRFD detector with keypoints (e.g. det_10g / det_2.5g / det_500m).</summary>
    public string? DetectorModelPath { get; set; }

    /// <summary>ArcFace-style recogniser: input 1×3×112×112 RGB, (x−127.5)/127.5; output embedding.</summary>
    public string? RecognizerModelPath { get; set; }

    /// <summary>Optional passive anti-spoofing model (MiniFASNet layout: 1×3×N×N, softmax classes).</summary>
    public string? LivenessModelPath { get; set; }

    /// <summary>Stored with templates — change when the recogniser model changes.</summary>
    public string RecognizerName { get; set; } = "face-arcface-v1";

    public int DetectorInputSize { get; set; } = 640;

    public float DetectionConfidence { get; set; } = 0.5f;

    public float NmsThreshold { get; set; } = 0.4f;

    /// <summary>Cosine similarity decision threshold. Calibrate on your own population (target FMR).</summary>
    public double Threshold { get; set; } = 0.40;

    /// <summary>Minimum face width relative to image width.</summary>
    public float MinFaceWidthRatio { get; set; } = 0.12f;

    /// <summary>Frames captured in one session must agree with each other at least this much.</summary>
    public double MinFrameConsistency { get; set; } = 0.30;

    public int MaxFrames { get; set; } = 5;

    public int LivenessInputSize { get; set; } = 80;

    public float LivenessCropScale { get; set; } = 2.7f;

    public int LivenessRealClassIndex { get; set; } = 1;

    public bool LivenessBgr { get; set; } = true;

    public float LivenessPixelScale { get; set; } = 1f;

    public bool LivenessApplySoftmax { get; set; } = true;

    public double LivenessThreshold { get; set; } = 0.80;

    public int IntraOpThreads { get; set; }
}
