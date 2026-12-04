namespace Nexid.Tenant.Application.Contracts;

public sealed record PasswordPolicyViewContracts(int MinLength, bool RequireUppercase, bool RequireLowercase, bool RequireDigit, bool RequireSymbol, bool HibpEnabled);
