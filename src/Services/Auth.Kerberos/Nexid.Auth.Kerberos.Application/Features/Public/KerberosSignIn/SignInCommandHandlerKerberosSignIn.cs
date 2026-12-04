using Nexid.Auth.Kerberos.Application.Contracts;
using Nexid.Auth.Kerberos.Application.Services;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;

namespace Nexid.Auth.Kerberos.Application.Features.Public.KerberosSignIn;

/// <summary>Handles <see cref="SignInCommandKerberosSignIn"/>.</summary>
public sealed class SignInCommandHandlerKerberosSignIn(ITenantContextTenancy tc, KerberosSignInService kerberos) : ICommandHandlerCqrs<SignInCommandKerberosSignIn, KerberosSignInResultContracts>
{
    public Task<KerberosSignInResultContracts> HandleAsync(SignInCommandKerberosSignIn command, CancellationToken ct) =>
        kerberos.SignInAsync(tc.Require(), command.Identity, ct);
}
