using Nexid.Common.SharedKernel;

namespace Nexid.Auth.SharedKernel;

[WireName("ReviewDecision")]
public enum ReviewDecisionDomain { Pending = 0, Keep = 1, Revoke = 2 }
