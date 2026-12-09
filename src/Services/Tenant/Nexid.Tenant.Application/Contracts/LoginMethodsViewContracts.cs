namespace Nexid.Tenant.Application.Contracts;

/// <param name="Kerberos">Windows integrated sign-in (SPNEGO) is configured for this tenant.</param>
/// <param name="Email">Passwordless e-mail sign-in (magic link and/or code), when the organisation and the application allow it.</param>
/// <param name="DomainRouting">E-mail domains are routed to identity providers: ask for the address first (identifier-first sign-in).</param>
public sealed record LoginMethodsViewContracts(bool Password, bool Passkey, bool Ldap, bool Kerberos, IReadOnlyList<LoginProviderViewContracts> Providers,
    BiometricLoginViewContracts? Biometric = null, EmailLoginViewContracts? Email = null, bool DomainRouting = false);
