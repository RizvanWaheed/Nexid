using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Session.Application.Features.Internal.Sessions;

/// <summary>POST <c>/internal/sessions/introspect</c>: Introspect a session cookie.</summary>
public sealed record IntrospectCommandSessions(TokenRequestContracts Req) : ICommandCqrs<OutcomeCqrs>;
