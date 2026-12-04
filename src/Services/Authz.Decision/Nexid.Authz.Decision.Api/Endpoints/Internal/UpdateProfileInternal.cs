using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Authz.Decision.Application.Contracts;
using Nexid.Authz.Decision.Application.Features.Profile;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Decision.Api.Endpoints.Internal;

/// <summary>PUT <c>/internal/v1/profile</c>: Replace the access profile from the Nexid console</summary>
public sealed class UpdateProfileInternal : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Internal()
            .MapPut("/profile", (AccessProfileInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.SendAsync(new UpdateAccessProfileCommandProfile(input), ct).ToHttpResultAsync())
            .WithName("decision.internal.profile.update")
            .WithSummary("Replace the access profile from the Nexid console");
}
