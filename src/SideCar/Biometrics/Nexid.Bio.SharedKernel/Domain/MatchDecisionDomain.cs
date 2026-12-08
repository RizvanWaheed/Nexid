using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Domain;

/// <summary>Outcome of a verification or identification. Rejected carries a reason code.</summary>
[WireName("MatchDecision")]
public enum MatchDecisionDomain
{
    Match = 1,
    NoMatch = 2,
    Rejected = 3,
}
