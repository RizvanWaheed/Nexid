using Nexid.Common.Cqrs;

namespace Nexid.Session.Application.Features.Account.Sessions;

/// <summary>DELETE <c>/api/account/sessions/{id:guid}</c>: Sign out a session.</summary>
public sealed record DeleteCommandSessions(Guid Id) : ICommandCqrs<OutcomeCqrs>;
