using Nexid.Bio.Domain;
using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Contracts;

[WireName("IdentificationResult")]
public sealed record IdentificationResultContracts(MatchDecisionDomain Decision, BiometricModalityDomain Modality, double Threshold, double Quality, double? Liveness, IReadOnlyList<IdentificationCandidateContracts> Candidates, int GallerySize, string? ReasonCode, string? Reason);
