using Nexid.Auth.SharedKernel;

namespace Nexid.Governance.Application.Contracts;

public sealed record ItemDecisionInputContracts(ReviewDecisionDomain Decision, string? Comment);
