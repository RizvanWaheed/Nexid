using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Application.Features.Internal.CibaDecisions;

/// <summary>Handles <see cref="DecideCommandCibaDecisions"/> (POST <c>/internal/oauth/ciba/{id}/decision</c>: Record an answer given on a phone).</summary>
public sealed class DecideCommandHandlerCibaDecisions(CibaService ciba) : ICommandHandlerCqrs<DecideCommandCibaDecisions, CibaDecisionResultContracts>
{
    public async Task<CibaDecisionResultContracts> HandleAsync(DecideCommandCibaDecisions command, CancellationToken ct)
    {
        return await ciba.DecideAsync(command.Id, command.Input.UserId, command.Input.Approve, command.Input.Via, command.Input.Via == "push" ? ["swk"] : [], ct);
    }
}
