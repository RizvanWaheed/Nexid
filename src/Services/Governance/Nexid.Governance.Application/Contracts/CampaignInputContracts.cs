namespace Nexid.Governance.Application.Contracts;

public sealed record CampaignInputContracts(string Name, Guid? ApplicationId, Guid? GroupId, Guid ReviewerId, DateTimeOffset DueAt, bool RevokeUndecided);
