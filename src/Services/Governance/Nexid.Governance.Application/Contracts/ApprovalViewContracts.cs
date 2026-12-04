namespace Nexid.Governance.Application.Contracts;

public sealed record ApprovalViewContracts(Guid Id, string Justification, int? DurationDays, DateTimeOffset CreatedAt, string Beneficiary, string Target, bool Privileged);
