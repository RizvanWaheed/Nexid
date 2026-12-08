namespace Nexid.Tenant.Application.Contracts;

/// <param name="Kerberos">Windows integrated sign-in (SPNEGO) is configured for this tenant.</param>
public sealed record LoginMethodsViewContracts(bool Password, bool Passkey, bool Ldap, bool Kerberos, IReadOnlyList<LoginProviderViewContracts> Providers,
    BiometricLoginViewContracts? Biometric = null);
