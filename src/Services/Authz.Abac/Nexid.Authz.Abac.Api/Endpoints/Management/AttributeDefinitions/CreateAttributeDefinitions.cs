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

/// <summary>POST <c>/v1/abac/attributes/definitions</c>: Document an attribute</summary>
public sealed class CreateAttributeDefinitions : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapPost("/attributes/definitions", (AttributeDefinitionInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.SendAsync(new DefineAttributeCommandAttributes(input), ct).ToHttpResultAsync())
            .WithName("abac.attributes.definitions.create")
            .WithSummary("Document an attribute");
}
