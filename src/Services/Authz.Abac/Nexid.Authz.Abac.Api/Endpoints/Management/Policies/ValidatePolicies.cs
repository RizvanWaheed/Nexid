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

/// <summary>POST <c>/v1/abac/policies/validate</c>: Compile a policy without saving it</summary>
public sealed class ValidatePolicies : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapPost("/policies/validate", (PolicyInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new ValidatePolicyQueryPolicies(input), ct))
            .WithName("abac.policies.validate")
            .WithSummary("Compile a policy without saving it");
}
