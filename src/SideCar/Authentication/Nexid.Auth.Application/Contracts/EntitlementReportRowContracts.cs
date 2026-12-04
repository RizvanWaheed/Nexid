using Nexid.Auth.SharedKernel;

namespace Nexid.Auth.Contracts;

public sealed record EntitlementReportRowContracts(Guid UserId, string UserName, string Application, string Role, string GrantedVia, AssignmentSourceDomain Source,
    DateTimeOffset GrantedAt, DateTimeOffset? ExpiresAt, bool Privileged);
