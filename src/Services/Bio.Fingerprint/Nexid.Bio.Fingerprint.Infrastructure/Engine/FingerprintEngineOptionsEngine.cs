namespace Nexid.Bio.Fingerprint.Infrastructure.Engine;

public sealed class FingerprintEngineOptionsEngine
{
    public const string SectionName = "Nexid:Biometrics:Engine";

    public bool Enabled { get; set; } = true;

    /// <summary>Scanner resolution. SourceAFIS normalises to 500 DPI internally.</summary>
    public int Dpi { get; set; } = 500;

    /// <summary>Effective DPI of contactless (camera) captures after the client crops to the fingertip.</summary>
    public int CameraDpi { get; set; } = 500;

    /// <summary>SourceAFIS similarity threshold. 40 ≈ FMR 0.01 %; raise for larger galleries.</summary>
    public double Threshold { get; set; } = 40;

    public bool EqualizeCameraCaptures { get; set; } = true;

    public int MaxFrames { get; set; } = 3;
}
