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

/// <summary>DELETE <c>/v1/abac/attributes/definitions/{id}</c>: Remove an attribute definition</summary>
public sealed class DeleteAttributeDefinitions : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapDelete("/attributes/definitions/{id:guid}", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.SendAsync(new DeleteAttributeDefinitionCommandAttributes(id), ct).ToHttpResultAsync())
            .WithName("abac.attributes.definitions.delete")
            .WithSummary("Remove an attribute definition");
}
