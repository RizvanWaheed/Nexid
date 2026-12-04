using Nexid.Auth.SharedKernel;

namespace Nexid.Privacy.Application.Contracts;

public sealed record MyDsarViewContracts(Guid Id, DsarTypeDomain Type, DsarStatusDomain Status, DateTimeOffset ReceivedAt, DateTimeOffset DueAt, DateTimeOffset? CompletedAt,
    string? ResolutionNotes, bool HasExport);
