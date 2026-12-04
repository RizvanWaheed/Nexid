using Nexid.Auth.Password.Application.Features.Internal.Credentials;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Password.Api.Endpoints.Internal.Credentials;

/// <summary>POST <c>/internal/credentials/check</c>: Check.</summary>
public sealed class CheckCredentials : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal/credentials");
        group.MapPost("/check", (CredentialCheckRequestContracts req, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new CheckCommandCredentials(req), ct));
    }
}
