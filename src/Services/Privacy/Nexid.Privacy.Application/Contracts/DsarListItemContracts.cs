using Nexid.Auth.SharedKernel;

namespace Nexid.Privacy.Application.Contracts;

public sealed record DsarListItemContracts(Guid Id, Guid? UserId, string SubjectEmail, DsarTypeDomain Type, DsarStatusDomain Status, string Channel, DateTimeOffset ReceivedAt,
    DateTimeOffset DueAt, DateTimeOffset? CompletedAt, bool Overdue, int DaysLeft);
