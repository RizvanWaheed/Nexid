namespace Nexid.Auth.Kerberos.Application.Contracts;

public sealed record KerberosSignInResultContracts(string? Assertion, string? Error);
