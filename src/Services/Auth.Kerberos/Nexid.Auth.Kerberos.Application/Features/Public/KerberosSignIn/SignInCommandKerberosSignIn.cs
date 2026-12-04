using Nexid.Auth.Kerberos.Application.Contracts;
using Nexid.Auth.Kerberos.Application.Services;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;

namespace Nexid.Auth.Kerberos.Application.Features.Public.KerberosSignIn;

/// <summary>GET <c>/api/auth/kerberos</c>: Windows integrated sign-in (SPNEGO) with the authenticated Kerberos principal.</summary>
public sealed record SignInCommandKerberosSignIn(string? Identity) : ICommandCqrs<KerberosSignInResultContracts>;
