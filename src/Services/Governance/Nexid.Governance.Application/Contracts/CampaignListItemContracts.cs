using Nexid.Auth.SharedKernel;

namespace Nexid.Governance.Application.Contracts;

public sealed record CampaignListItemContracts(Guid Id, string Name, Guid? ApplicationId, Guid? GroupId, Guid ReviewerId, DateTimeOffset DueAt, ReviewCampaignStatusDomain Status,
    bool RevokeUndecided, DateTimeOffset CreatedAt, DateTimeOffset? ClosedAt, string? Reviewer, int Total, int Decided, int Revoked);
