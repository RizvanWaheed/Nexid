using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Tenant.Application.Contracts;
using Nexid.Tenant.Application.Features.Public.Onboarding;
using Nexid.Common.Hosting;

namespace Nexid.Tenant.Api.Endpoints.Public.Onboarding;

/// <summary>POST <c>/api/onboarding/signup</c>: Sign up a new organisation.</summary>
public sealed class SignUpOnboarding : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/onboarding");
        group.MapPost("/signup", (SignupRequestContracts req, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new SignUpCommandOnboarding(req), ct).ToHttpResultAsync());
    }
}
