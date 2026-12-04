using Nexid.Auth.Password.Application.Features.Internal.Passwords;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Password.Api.Endpoints.Internal.Passwords;

/// <summary>POST <c>/internal/passwords/validate</c>: Validate.</summary>
/// <remarks>204 when acceptable; 400 problem (with per-rule errors) otherwise.</remarks>
public sealed class ValidatePasswords : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapPost("/passwords/validate", (ValidatePasswordRequestContracts req, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new ValidateCommandPasswords(req), ct).ToHttpResultAsync());
    }
}
