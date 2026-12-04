namespace Nexid.Tenant.Application.Contracts;

public sealed record AuthApplicationViewContracts(string DisplayName, string? LogoUrl, bool MfaRequired);
