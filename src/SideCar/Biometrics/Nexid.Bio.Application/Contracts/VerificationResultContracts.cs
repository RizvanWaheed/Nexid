using Nexid.Bio.Domain;
using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Contracts;

/// <summary>1:1 outcome. NoMatch and Rejected are results, not errors; Rejected carries a reason code.</summary>
[WireName("VerificationResult")]
public sealed record VerificationResultContracts(MatchDecisionDomain Decision, BiometricModalityDomain Modality, double? Score, double Threshold, double Quality, double? Liveness, string? ReasonCode, string? Reason)
{
    public bool IsMatch => Decision == MatchDecisionDomain.Match;
}
