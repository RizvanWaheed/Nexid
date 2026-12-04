namespace Nexid.Session.Application.Contracts;

public sealed record BulkRevokeRequestContracts(List<Guid>? SessionIds, Guid? UserId, bool AllUsers, string? Reason);
