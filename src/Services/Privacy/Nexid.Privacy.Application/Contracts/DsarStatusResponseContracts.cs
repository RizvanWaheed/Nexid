using Nexid.Auth.SharedKernel;

namespace Nexid.Privacy.Application.Contracts;

public sealed record DsarStatusResponseContracts(Guid Id, DsarStatusDomain Status, DateTimeOffset? CompletedAt);
