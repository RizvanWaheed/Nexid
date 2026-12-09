namespace Nexid.Bio.Contracts;

/// <summary>Result of stages 1–2 (capture, quality, liveness, extraction): a raw template or a rejection.</summary>
public sealed class CaptureOutcomeContracts
{
    public required double Threshold { get; init; }
    public byte[]? Template { get; init; }
    public double Quality { get; init; }
    public LivenessResultContracts? Liveness { get; init; }
    public string? RejectionCode { get; init; }
    public string? RejectionReason { get; init; }
    public bool IsRejected => RejectionCode is not null;
}
