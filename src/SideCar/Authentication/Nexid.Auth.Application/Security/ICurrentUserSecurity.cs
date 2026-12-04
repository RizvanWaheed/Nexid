using Nexid.Auth.SharedKernel;
using System.Globalization;
using System.Security.Claims;

namespace Nexid.Auth.Security;

/// <summary>Port implemented by <c>ICurrentUserSecurity</c>.</summary>
public interface ICurrentUserSecurity
{
    bool IsUser { get; }
    bool IsService { get; }
    Guid? UserIdOrNull { get; }
    Guid UserId { get; }
    Guid? ActorId { get; }
    string? DisplayName { get; }
    string? CallingService { get; }
    Guid? TenantId { get; }
    Guid? HomeTenantId { get; }
    Guid? SessionId { get; }
    IReadOnlyList<string> Amr { get; }
    bool HasMfa { get; }
    DateTimeOffset? AuthTime { get; }
    AdminRoleDomain AdminRole { get; }
    bool IsTenantAdmin { get; }
    bool IsActingOnChildTenant { get; }
}
