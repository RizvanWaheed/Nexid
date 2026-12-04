using Nexid.Auth.SharedKernel;

namespace Nexid.Governance.Application.Contracts;

public sealed record MyAccessRequestViewContracts(Guid Id, AccessRequestStatusDomain Status, string Justification, int? DurationDays, DateTimeOffset CreatedAt,
    DateTimeOffset? DecidedAt, string? DecisionComment, string Target);
