using Nexid.Auth.Totp.Application.Features.Account.Mfa;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Totp.Api.Endpoints.Account.Mfa;

/// <summary>POST <c>/api/account/mfa/recovery-codes</c>: Create recovery code.</summary>
public sealed class RegenerateRecoveryCodesMfa : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/mfa");
        group.MapPost("/recovery-codes", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new RegenerateRecoveryCodesCommandMfa(), ct));
    }
}
