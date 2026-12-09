using Nexid.Bio.Contracts;
using Nexid.Bio.Domain;

namespace Nexid.Bio.Abstractions;

/// <summary>Presentation attack detection (anti-spoofing).</summary>
public interface ILivenessDetectorAbstractions
{
    bool Supports(BiometricModalityDomain modality);

    ValueTask<LivenessResultContracts> EvaluateAsync(BiometricModalityDomain modality, IReadOnlyList<QualifiedFrameContracts> frames, CancellationToken cancellationToken);
}
