using Nexid.Authz.Abac.Application.Contracts;
using Nexid.Authz.Abac.Application.Features.Attributes;
using Nexid.Authz.Abac.Application.Features.Check;
using Nexid.Authz.Abac.Application.Features.Policies;
using Nexid.Authz.Abac.Application.Features.Settings;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Abac.Api.Endpoints.Management.AttributeDefinitions;

/// <summary>GET <c>/v1/abac/attributes/definitions</c>: Attribute catalogue with usage</summary>
public sealed class ListAttributeDefinitions : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapGet("/attributes/definitions", (IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new ListAttributeDefinitionsQueryAttributes(), ct))
            .WithName("abac.attributes.definitions.list")
            .WithSummary("Attribute catalogue with usage");
}
