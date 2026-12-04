using System.Text.Encodings.Web;
using Nexid.Auth.Kerberos.Application.Contracts;
using Nexid.Auth.Kerberos.Application.Services;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;

namespace Nexid.Auth.Kerberos.Application.Features.Internal.LoginOptions;

/// <summary>Handles <see cref="GetQueryLoginOptions"/> (GET <c>/internal/login-options</c>: List login options).</summary>
public sealed class GetQueryHandlerLoginOptions(ITenantContextTenancy tc, KerberosSignInService svc) : IQueryHandlerCqrs<GetQueryLoginOptions, KerberosLoginOptionsContracts>
{
    public Task<KerberosLoginOptionsContracts> HandleAsync(GetQueryLoginOptions query, CancellationToken ct)
    {
        return svc.LoginOptionsAsync(tc.Require(), ct);
    }
}
