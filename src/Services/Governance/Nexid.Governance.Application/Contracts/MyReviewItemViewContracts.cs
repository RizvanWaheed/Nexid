using Nexid.Auth.SharedKernel;

namespace Nexid.Governance.Application.Contracts;

public sealed record MyReviewItemViewContracts(Guid Id, string EntitlementLabel, ReviewDecisionDomain Decision, string? Comment, string Campaign, DateTimeOffset DueAt, PersonViewContracts User);
