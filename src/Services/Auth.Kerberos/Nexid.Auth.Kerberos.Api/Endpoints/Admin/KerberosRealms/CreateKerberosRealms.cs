using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Nexid.Auth.Kerberos.Application.Contracts;
using Nexid.Auth.Kerberos.Application.Features.Admin.KerberosRealms;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;
using static Nexid.Auth.Kerberos.Api.Endpoints.KerberosEndpointSupportCommon;

namespace Nexid.Auth.Kerberos.Api.Endpoints.Admin.KerberosRealms;

/// <summary>POST <c>/api/admin/kerberos/realms</c>: Add Kerberos realm.</summary>
public sealed class CreateKerberosRealms : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/kerberos/realms");
        group.MapPost("/", (RealmInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new CreateCommandKerberosRealms(input), ct).ToHttpResultAsync());
    }
}
