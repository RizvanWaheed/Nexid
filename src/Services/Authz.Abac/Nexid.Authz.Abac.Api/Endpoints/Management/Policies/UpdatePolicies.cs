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

/// <summary>PUT <c>/v1/abac/policies/{name}</c>: Replace a policy</summary>
public sealed class UpdatePolicies : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapPut("/policies/{name}", (string name, PolicyInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.SendAsync(new UpdatePolicyCommandPolicies(name, input), ct).ToHttpResultAsync())
            .WithName("abac.policies.update")
            .WithSummary("Replace a policy");
}
