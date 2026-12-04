namespace Nexid.Governance.Application.Contracts;

public sealed record AccessRequestInputContracts(Guid? AppRoleId, Guid? GroupId, string Justification, int? DurationDays);
