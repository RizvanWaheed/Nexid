using Nexid.Common.Cqrs;
using Nexid.Session.Application.Contracts;

namespace Nexid.Session.Application.Features.Account.Sessions;

/// <summary>POST <c>/api/session/step-up</c>: Step up.</summary>
public sealed record StepUpCommandSessions : ICommandCqrs<StepUpResponseContracts>;
