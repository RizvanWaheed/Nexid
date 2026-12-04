namespace Nexid.Auth.Passkey.Application.Services;

/// <summary>Ceremony state kept in the distributed cache between options and verification (5 minutes).</summary>
public sealed record AssertionFlowServices(string OptionsJson, Guid? UserId, Guid TenantId, Guid? PendingId);
