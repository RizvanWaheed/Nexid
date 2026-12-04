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

/// <summary>DELETE <c>/v1/abac/attributes/{key}</c>: Delete stored attributes</summary>
public sealed class DeleteAttributes : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapDelete("/attributes/{key}", (string key, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.SendAsync(new DeleteAttributesCommandAttributes(key), ct).ToHttpResultAsync())
            .WithName("abac.attributes.delete")
            .WithSummary("Delete stored attributes");
}
