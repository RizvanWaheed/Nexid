using Nexid.Common.Cqrs;

namespace Nexid.Session.Application.Features.Internal.Sessions;

/// <summary>POST <c>/internal/sessions/{id:guid}/revoke</c>: Revoke a session.</summary>
public sealed record RevokeCommandSessions(Guid Id, string? Reason) : ICommandCqrs<OutcomeCqrs>;
