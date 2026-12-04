namespace Nexid.Auth.Security;

/// <summary>Validated pending-MFA handle: the user must present a second factor for this pending sign-in.</summary>
public sealed record PendingSignInSecurity(Guid PendingId, Guid UserId, Guid TenantId);
