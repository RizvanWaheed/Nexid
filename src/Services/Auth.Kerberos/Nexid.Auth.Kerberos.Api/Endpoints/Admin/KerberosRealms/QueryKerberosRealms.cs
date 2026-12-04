using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Nexid.Auth.Kerberos.Application.Features.Admin.KerberosRealms;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;
using static Nexid.Auth.Kerberos.Api.Endpoints.KerberosEndpointSupportCommon;

namespace Nexid.Auth.Kerberos.Api.Endpoints.Admin.KerberosRealms;

/// <summary>GET <c>/api/admin/kerberos/realms</c>: List Kerberos realms.</summary>
public sealed class QueryKerberosRealms : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/kerberos/realms");
        group.MapGet("/", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ListQueryKerberosRealms(), ct));
    }
}
