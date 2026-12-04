using Nexid.Common.Cqrs;
using Nexid.Session.Application.Contracts;

namespace Nexid.Session.Application.Features.Public.Sessions;

/// <summary>POST <c>/api/session/establish</c>: Establish the session after authentication.</summary>
public sealed record EstablishCommandSessions(EstablishSessionRequestContracts Req) : ICommandCqrs<EstablishSessionResponseContracts>;
