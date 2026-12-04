using Nexid.Common.Cqrs;
using Nexid.Session.Application.Contracts;
using Nexid.Session.Application.Services;

namespace Nexid.Session.Application.Features.Account.Sessions;

/// <summary>Handles <see cref="StepUpCommandSessions"/> (POST <c>/api/session/step-up</c>: Step up).</summary>
public sealed class StepUpCommandHandlerSessions(SignInOrchestratorServices flow) : ICommandHandlerCqrs<StepUpCommandSessions, StepUpResponseContracts>
{
    public Task<StepUpResponseContracts> HandleAsync(StepUpCommandSessions command, CancellationToken ct)
    {
        return flow.BeginStepUpAsync(ct);
    }
}
