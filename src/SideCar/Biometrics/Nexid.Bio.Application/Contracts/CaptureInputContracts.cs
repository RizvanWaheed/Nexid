using Nexid.Bio.Domain;

namespace Nexid.Bio.Contracts;

/// <summary>One capture: the encoded frames (JPEG, PNG, BMP or WebP) with their position and source.</summary>
public sealed record CaptureInputContracts(BiometricModalityDomain Modality, BiometricPositionDomain Position, CaptureSourceDomain Source, IReadOnlyList<ReadOnlyMemory<byte>> Images);
