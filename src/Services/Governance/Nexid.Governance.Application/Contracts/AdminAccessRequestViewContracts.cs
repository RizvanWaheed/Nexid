using Nexid.Auth.SharedKernel;

namespace Nexid.Governance.Application.Contracts;

public sealed record AdminAccessRequestViewContracts(Guid Id, AccessRequestStatusDomain Status, string Justification, int? DurationDays, DateTimeOffset CreatedAt,
    DateTimeOffset? DecidedAt, Guid? DecidedBy, string? DecisionComment, PersonViewContracts Beneficiary, string Target, bool Privileged);
