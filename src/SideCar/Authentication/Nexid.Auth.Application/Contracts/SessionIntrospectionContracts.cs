using Nexid.Auth.SharedKernel;

namespace Nexid.Auth.Contracts;

/// <summary>Result of validating a browser session token (gateway → Session service).</summary>
public sealed record SessionIntrospectionContracts(
    bool Active,
    Guid SessionId,
    Guid UserId,
    Guid TenantId,
    string DisplayName,
    AdminRoleDomain AdminRole,
    IReadOnlyList<string> Amr,
    DateTimeOffset AuthTime);
