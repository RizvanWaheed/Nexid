using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Nexid.Auth.SharedKernel;

namespace Nexid.Auth.Security;

/// <summary>Identity of the caller as asserted by the gateway (users) or by a calling service (act claim).</summary>
public sealed class CurrentUserSecurity(IHttpContextAccessor accessor) : ICurrentUserSecurity
{
    private ClaimsPrincipal Principal => accessor.HttpContext?.User ?? new ClaimsPrincipal();

    public bool IsUser => Principal.FindFirstValue(NexidClaimsSecurity.Use) == TokenUsesSecurity.User;
    public bool IsService => Principal.FindFirstValue(NexidClaimsSecurity.Use) == TokenUsesSecurity.Service;

    public Guid? UserIdOrNull => IsUser && Guid.TryParse(Principal.FindFirstValue(NexidClaimsSecurity.Subject), out var id) ? id : null;
    public Guid UserId => UserIdOrNull ?? throw new UnauthorizedExceptionDomain("Sign in first.");

    /// <summary>User on whose behalf the request runs: the signed-in user or the user propagated by a calling service.</summary>
    public Guid? ActorId => UserIdOrNull ?? (Guid.TryParse(Principal.FindFirstValue(NexidClaimsSecurity.Actor), out var a) ? a : null);
    public string? DisplayName => Principal.FindFirstValue(NexidClaimsSecurity.Name);
    public string? CallingService => Principal.FindFirstValue(NexidClaimsSecurity.Service);

    public Guid? TenantId => Guid.TryParse(Principal.FindFirstValue(NexidClaimsSecurity.TenantId), out var t) ? t : null;
    public Guid? HomeTenantId => Guid.TryParse(Principal.FindFirstValue(NexidClaimsSecurity.HomeTenantId), out var t) ? t : TenantId;
    public Guid? SessionId => Guid.TryParse(Principal.FindFirstValue(NexidClaimsSecurity.SessionId), out var s) ? s : null;
    public IReadOnlyList<string> Amr => Principal.FindAll(NexidClaimsSecurity.AuthMethod).Select(c => c.Value).ToList();
    public bool HasMfa => Amr.Contains("mfa");
    public DateTimeOffset? AuthTime =>
        long.TryParse(Principal.FindFirstValue(NexidClaimsSecurity.AuthTime), NumberStyles.Integer, CultureInfo.InvariantCulture, out var t)
            ? DateTimeOffset.FromUnixTimeSeconds(t) : null;

    public AdminRoleDomain AdminRole => Enum.TryParse<AdminRoleDomain>(Principal.FindFirstValue(NexidClaimsSecurity.AdminRole), out var r) ? r : AdminRoleDomain.None;
    public bool IsTenantAdmin => IsUser && AdminRole == AdminRoleDomain.TenantAdmin;
    /// <summary>True when an administrator is managing a descendant tenant (hierarchy delegation).</summary>
    public bool IsActingOnChildTenant => HomeTenantId != TenantId;
}
