using Nexid.AppRegistry.Application.Services;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.AppRegistry.Application.Features.Internal.Applications;

/// <summary>Handles <see cref="DecideCommandApplications"/> (POST <c>/internal/applications/{id:guid}/decide</c>: Policy decision for an application).</summary>
public sealed class DecideCommandHandlerApplications(PolicyDecisionPointServices pdp) : ICommandHandlerCqrs<DecideCommandApplications, AppPolicyDecisionContracts>
{
    public Task<AppPolicyDecisionContracts> HandleAsync(DecideCommandApplications command, CancellationToken ct)
    {
        var id = command.Id;
        var request = command.Request;
        return pdp.DecideAsync(id, request, ct);
    }
}
