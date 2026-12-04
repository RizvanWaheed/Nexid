using Nexid.Common.Cqrs;

namespace Nexid.Session.Application.Features.Admin.Sessions;

/// <summary>DELETE <c>/api/admin/sessions/{id:guid}</c>: Revoke a session.</summary>
public sealed record RevokeCommandSessions(Guid Id) : ICommandCqrs<OutcomeCqrs>;
