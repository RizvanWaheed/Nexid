using Nexid.Auth.SharedKernel;

namespace Nexid.Governance.Application.Contracts;

public sealed record CampaignItemViewContracts(Guid Id, string EntitlementLabel, ReviewDecisionDomain Decision, DateTimeOffset? DecidedAt, string? Comment, PersonViewContracts User);
