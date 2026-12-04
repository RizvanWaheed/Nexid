using Nexid.Auth.SharedKernel;

namespace Nexid.Privacy.Application.Contracts;

public sealed record DsarDetailViewContracts(Guid Id, Guid? UserId, string SubjectEmail, DsarTypeDomain Type, DsarStatusDomain Status, string? Details, string Channel,
    DateTimeOffset ReceivedAt, DateTimeOffset DueAt, DateTimeOffset? CompletedAt, Guid? HandledBy, string? ResolutionNotes, bool HasExport,
    bool ErasureInProgress, DsarSubjectViewContracts? Subject);
