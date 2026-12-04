using Nexid.Auth.SharedKernel;

namespace Nexid.Governance.Application.Contracts;

public sealed record CampaignDetailViewContracts(Guid Id, string Name, Guid? ApplicationId, Guid? GroupId, Guid ReviewerId, DateTimeOffset DueAt, ReviewCampaignStatusDomain Status,
    bool RevokeUndecided, DateTimeOffset? ClosedAt, IReadOnlyList<CampaignItemViewContracts> Items);
