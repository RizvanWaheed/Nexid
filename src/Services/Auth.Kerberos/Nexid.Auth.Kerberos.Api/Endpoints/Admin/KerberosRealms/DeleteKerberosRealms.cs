using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Nexid.Auth.Kerberos.Application.Features.Admin.KerberosRealms;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;
using static Nexid.Auth.Kerberos.Api.Endpoints.KerberosEndpointSupportCommon;

namespace Nexid.Auth.Kerberos.Api.Endpoints.Admin.KerberosRealms;

/// <summary>DELETE <c>/api/admin/kerberos/realms/{id:guid}</c>: Delete Kerberos realm.</summary>
public sealed class DeleteKerberosRealms : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/kerberos/realms");
        group.MapDelete("/{id:guid}", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new DeleteCommandKerberosRealms(id), ct).ToHttpResultAsync());
    }
}
