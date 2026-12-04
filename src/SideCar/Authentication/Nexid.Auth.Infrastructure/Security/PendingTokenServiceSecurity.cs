using System.Security.Claims;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Security;

/// <summary>Pending-MFA handles are issued only by the Session service and validated by the second-factor services.</summary>
public sealed class PendingTokenServiceSecurity(InternalTokenServiceSecurity tokens) : IPendingTokenServiceSecurity
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);
    private static readonly string[] Issuers = [TokenIssuersSecurity.For(ServiceNames.Session)];

    public string Issue(Guid pendingId, Guid userId, Guid tenantId) =>
        tokens.Issue(
        [
            new Claim(NexidClaimsSecurity.PendingId, pendingId.ToString()),
            new Claim(NexidClaimsSecurity.Subject, userId.ToString()),
            new Claim(NexidClaimsSecurity.TenantId, tenantId.ToString()),
        ], TokenUsesSecurity.Pending, Lifetime);

    public async Task<PendingSignInSecurity?> ValidateAsync(string? token)
    {
        var p = await tokens.ValidateAsync(token, TokenUsesSecurity.Pending, allowedIssuers: Issuers);
        return p is not null
               && Guid.TryParse(p.FindFirstValue(NexidClaimsSecurity.PendingId), out var pid)
               && Guid.TryParse(p.FindFirstValue(NexidClaimsSecurity.Subject), out var uid)
               && Guid.TryParse(p.FindFirstValue(NexidClaimsSecurity.TenantId), out var tid)
            ? new PendingSignInSecurity(pid, uid, tid)
            : null;
    }

    /// <summary>Validates and enforces that the pending sign-in belongs to the tenant of the current request.</summary>
    public async Task<PendingSignInSecurity> RequireAsync(string? token, Guid? currentTenant)
    {
        var pending = await ValidateAsync(token)
                      ?? throw new UnauthorizedExceptionDomain("The sign-in attempt expired. Start again.", "pending_expired");
        if (currentTenant is Guid t && t != pending.TenantId) throw new ForbiddenExceptionDomain("Tenant mismatch.");
        return pending;
    }
}
