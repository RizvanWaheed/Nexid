using System.Security.Claims;

namespace Nexid.Auth.Security;

/// <summary>Port implemented by <c>PendingTokenServiceSecurity</c>.</summary>
public interface IPendingTokenServiceSecurity
{
    string Issue(Guid pendingId, Guid userId, Guid tenantId);
    Task<PendingSignInSecurity?> ValidateAsync(string? token);
    Task<PendingSignInSecurity> RequireAsync(string? token, Guid? currentTenant);
}
