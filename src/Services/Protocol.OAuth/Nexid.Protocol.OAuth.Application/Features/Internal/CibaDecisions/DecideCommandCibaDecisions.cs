using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;

namespace Nexid.Protocol.OAuth.Application.Features.Internal.CibaDecisions;

/// <summary>POST <c>/internal/oauth/ciba/{id}/decision</c>: Record an answer given on a phone.</summary>
public sealed record DecideCommandCibaDecisions(Guid Id, CibaInternalDecisionContracts Input) : ICommandCqrs<CibaDecisionResultContracts>;
