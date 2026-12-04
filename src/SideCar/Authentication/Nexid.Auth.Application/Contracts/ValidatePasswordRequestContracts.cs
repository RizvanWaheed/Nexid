using Nexid.Auth.SharedKernel;

namespace Nexid.Auth.Contracts;

/// <summary>Pre-flight password check (e.g. before a tenant exists). Without a policy the current tenant's policy is used.</summary>
public sealed record ValidatePasswordRequestContracts(string Password, string? UserName, string? Email, PasswordPolicyDomain? Policy);
