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

/// <summary>DELETE <c>/v1/abac/policies/{name}</c>: Delete a policy</summary>
public sealed class DeletePolicies : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapDelete("/policies/{name}", (string name, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.SendAsync(new DeletePolicyCommandPolicies(name), ct).ToHttpResultAsync())
            .WithName("abac.policies.delete")
            .WithSummary("Delete a policy");
}
