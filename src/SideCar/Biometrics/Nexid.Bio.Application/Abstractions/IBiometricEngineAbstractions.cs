using Nexid.Bio.Contracts;
using Nexid.Bio.Domain;

namespace Nexid.Bio.Abstractions;

/// <summary>
/// Feature extraction + matching for one modality. Implementations are singletons and must be thread-safe.
/// Extraction and matching live together so that template format and score scale always agree.
/// </summary>
public interface IBiometricEngineAbstractions
{
    BiometricModalityDomain Modality { get; }

    /// <summary>Stored with every template; templates only match templates of the same algorithm.</summary>
    string Algorithm { get; }

    bool IsAvailable { get; }

    double DefaultThreshold { get; }

    int MinFrames { get; }

    int MaxFrames { get; }

    /// <summary>Turns quality-gated frames into a raw (unprotected) template.</summary>
    /// <exception cref="BiometricCaptureExceptionDomain">The trait could not be found/extracted.</exception>
    ValueTask<byte[]> ExtractAsync(IReadOnlyList<QualifiedFrameContracts> frames, ExtractionContextContracts context, CancellationToken cancellationToken);

    IPreparedTemplateAbstractions Prepare(byte[] template);

    IBiometricProbeAbstractions CreateProbe(byte[] template);
}
