using Nexid.Bio.Domain;

namespace Nexid.Bio.Contracts;

public sealed record ExtractionContextContracts(BiometricPositionDomain Position, CaptureSourceDomain Source);
