using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.Saml.Application.Features.Admin.SamlSettings;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.Saml.Api.Endpoints.Admin.SamlSettings;

/// <summary>POST <c>/api/admin/saml/signing-key/rotate</c>: Rotate the tenant SAML signing key.</summary>
public sealed class RotateSigningKeySamlSettings : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/saml");
        group.MapPost("/signing-key/rotate", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new RotateSigningKeyCommandSamlSettings(), ct).ToHttpResultAsync());
    }
}
