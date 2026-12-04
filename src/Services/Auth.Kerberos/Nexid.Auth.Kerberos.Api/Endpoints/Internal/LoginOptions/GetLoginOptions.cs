using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Nexid.Auth.Kerberos.Application.Features.Internal.LoginOptions;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;
using static Nexid.Auth.Kerberos.Api.Endpoints.KerberosEndpointSupportCommon;

namespace Nexid.Auth.Kerberos.Api.Endpoints.Internal.LoginOptions;

/// <summary>GET <c>/internal/login-options</c>: List login options.</summary>
public sealed class GetLoginOptions : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapGet("/login-options", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetQueryLoginOptions(), ct));
    }
}
