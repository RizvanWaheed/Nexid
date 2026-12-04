using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.Saml.Application.Features.Admin.SamlIdentityProviders;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.Saml.Api.Endpoints.Admin.SamlIdentityProviders;

/// <summary>GET <c>/api/admin/saml/identity-providers</c>: List identity providers.</summary>
public sealed class QuerySamlIdentityProviders : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/saml/identity-providers");
        group.MapGet("/", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ListQuerySamlIdentityProviders(), ct));
    }
}
