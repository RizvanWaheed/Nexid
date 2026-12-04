using Nexid.Authz.Abac.Application.Contracts;
using Nexid.Authz.Abac.Application.Features.Attributes;
using Nexid.Authz.Abac.Application.Features.Check;
using Nexid.Authz.Abac.Application.Features.Policies;
using Nexid.Authz.Abac.Application.Features.Settings;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Abac.Api.Endpoints.Management.Settings;

/// <summary>PUT <c>/v1/abac/settings</c>: Set the policy combining algorithm</summary>
public sealed class UpdateSettings : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapPut("/settings", (SettingsInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.SendAsync(new UpdateSettingsCommandSettings(input), ct).ToHttpResultAsync())
            .WithName("abac.settings.update")
            .WithSummary("Set the policy combining algorithm");
}
