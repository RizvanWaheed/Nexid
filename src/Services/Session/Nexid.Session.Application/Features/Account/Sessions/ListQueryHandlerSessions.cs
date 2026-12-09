using Nexid.Auth.Security;
using Nexid.Common.Cqrs;
using Nexid.Session.Application.Contracts;
using Nexid.Session.Application.Features.Common;
using Nexid.Session.Application.Services;
using static Nexid.Session.Application.Features.Common.SessionViewsCommon;

namespace Nexid.Session.Application.Features.Account.Sessions;

/// <summary>Handles <see cref="ListQuerySessions"/> (GET <c>/api/account/sessions</c>: List my sessions).</summary>
public sealed class ListQueryHandlerSessions(ICurrentUserSecurity user, SessionManagerServices sessions) : IQueryHandlerCqrs<ListQuerySessions, IEnumerable<SessionViewContracts>>
{
    public async Task<IEnumerable<SessionViewContracts>> HandleAsync(ListQuerySessions query, CancellationToken ct)
    {
        return (await sessions.ListActiveAsync(user.UserId, ct)).Select(s => s.ToView(user.SessionId));
    }
}
