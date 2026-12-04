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

/// <summary>GET <c>/v1/abac/policies/{name}</c>: Get a policy</summary>
public sealed class GetPolicies : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapGet("/policies/{name}", (string name, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new GetPolicyQueryPolicies(name), ct).OkOrNotFoundAsync())
            .WithName("abac.policies.get")
            .WithSummary("Get a policy");
}
