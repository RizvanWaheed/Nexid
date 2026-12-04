using Nexid.Authz.Abac.Application.Contracts;
using Nexid.Authz.Abac.Application.Features.Attributes;
using Nexid.Authz.Abac.Application.Features.Check;
using Nexid.Authz.Abac.Application.Features.Policies;
using Nexid.Authz.Abac.Application.Features.Settings;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Abac.Api.Endpoints.Management.Attributes;

/// <summary>GET <c>/v1/abac/attributes/{key}</c>: Get stored attributes</summary>
public sealed class GetAttributes : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapGet("/attributes/{key}", (string key, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new GetAttributesQueryAttributes(key), ct).OkOrNotFoundAsync())
            .WithName("abac.attributes.get")
            .WithSummary("Get stored attributes");
}
