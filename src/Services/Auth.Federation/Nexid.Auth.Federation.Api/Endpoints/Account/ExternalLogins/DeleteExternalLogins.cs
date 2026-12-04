using Nexid.Auth.Federation.Application.Features.Account.ExternalLogins;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Federation.Api.Endpoints.Account.ExternalLogins;

/// <summary>DELETE <c>/api/account/external-logins/{id:guid}</c>: Delete external login.</summary>
public sealed class DeleteExternalLogins : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/external-logins");
        group.MapDelete("/{id:guid}", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new DeleteCommandExternalLogins(id), ct).ToHttpResultAsync());
    }
}
