using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Contracts;
using Nexid.Directory.Application.Features.Account.Profile;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Account.Profile;

/// <summary>PUT <c>/api/account/me</c>: Update my profile.</summary>
public sealed class UpdateProfile : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account");
        group.MapPut("/me", (ProfileUpdateRequestContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new UpdateCommandProfile(input), ct).ToHttpResultAsync());
    }
}
