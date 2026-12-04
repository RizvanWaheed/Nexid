using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Authz.Security;
using Nexid.Authz.Decision.Application.Contracts;
using Nexid.Authz.Decision.Application.Features.Entitlements;
using Nexid.Authz.Decision.Application.Features.Profile;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Decision.Api.Endpoints.Management.Profile;

/// <summary>PUT <c>/v1/decision/profile</c>: Enabled models and entitlement delivery (api, token, cache)</summary>
public sealed class UpdateProfile : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapPut("/profile", (AccessProfileInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.SendAsync(new UpdateAccessProfileCommandProfile(input), ct).ToHttpResultAsync())
            .WithName("decision.profile.update")
            .WithSummary("Enabled models and entitlement delivery (api, token, cache)");
}
