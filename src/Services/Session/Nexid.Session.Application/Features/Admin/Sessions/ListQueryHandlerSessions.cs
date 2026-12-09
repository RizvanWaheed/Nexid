using Nexid.Auth.Security;
using Nexid.Common.Cqrs;
using Nexid.Session.Application.Contracts;
using Nexid.Session.Application.Features.Common;
using Nexid.Session.Application.Services;
using static Nexid.Session.Application.Features.Common.SessionViewsCommon;

namespace Nexid.Session.Application.Features.Admin.Sessions;

/// <summary>Handles <see cref="ListQuerySessions"/> (GET <c>/api/admin/sessions</c>: List sessions).</summary>
public sealed class ListQueryHandlerSessions(ICurrentUserSecurity user, SessionManagerServices sessions) : IQueryHandlerCqrs<ListQuerySessions, IEnumerable<SessionViewContracts>>
{
    public async Task<IEnumerable<SessionViewContracts>> HandleAsync(ListQuerySessions query, CancellationToken ct)
    {
        var userId = query.UserId;
        return (await sessions.ListActiveAsync(userId, ct)).Select(s => s.ToView(user.SessionId));
    }
}
