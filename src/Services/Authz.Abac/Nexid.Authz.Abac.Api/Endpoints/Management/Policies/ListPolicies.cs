using Nexid.Authz.Abac.Application.Contracts;
using Nexid.Authz.Abac.Application.Features.Attributes;
using Nexid.Authz.Abac.Application.Features.Check;
using Nexid.Authz.Abac.Application.Features.Policies;
using Nexid.Authz.Abac.Application.Features.Settings;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Abac.Api.Endpoints.Management.Policies;

/// <summary>GET <c>/v1/abac/policies</c>: List policies in evaluation order</summary>
public sealed class ListPolicies : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapGet("/policies", (string? resourceType, string? action, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new ListPoliciesQueryPolicies(resourceType, action), ct))
            .WithName("abac.policies.list")
            .WithSummary("List policies in evaluation order");
}
