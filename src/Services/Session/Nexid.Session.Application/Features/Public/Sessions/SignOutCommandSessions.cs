using Nexid.Common.Cqrs;

namespace Nexid.Session.Application.Features.Public.Sessions;

/// <summary>POST <c>/api/session/logout</c>: Sign out.</summary>
public sealed record SignOutCommandSessions : ICommandCqrs<OutcomeCqrs>;
