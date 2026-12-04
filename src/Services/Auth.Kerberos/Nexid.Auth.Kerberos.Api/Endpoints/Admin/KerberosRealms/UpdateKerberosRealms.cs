using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Nexid.Auth.Kerberos.Application.Contracts;
using Nexid.Auth.Kerberos.Application.Features.Admin.KerberosRealms;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;
using static Nexid.Auth.Kerberos.Api.Endpoints.KerberosEndpointSupportCommon;

namespace Nexid.Auth.Kerberos.Api.Endpoints.Admin.KerberosRealms;

/// <summary>PUT <c>/api/admin/kerberos/realms/{id:guid}</c>: Update Kerberos realm.</summary>
public sealed class UpdateKerberosRealms : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/kerberos/realms");
        group.MapPut("/{id:guid}", (Guid id, RealmInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new UpdateCommandKerberosRealms(id, input), ct));
    }
}
