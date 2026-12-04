using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Session.Application.Services;

namespace Nexid.Session.Application.Features.Internal.Sessions;

/// <summary>Handles <see cref="IsActiveQuerySessions"/> (GET <c>/internal/sessions/{id:guid}/active</c>: Is the session active).</summary>
public sealed class IsActiveQueryHandlerSessions(SessionManagerServices sessions) : IQueryHandlerCqrs<IsActiveQuerySessions, BoolDtoContracts>
{
    public async Task<BoolDtoContracts> HandleAsync(IsActiveQuerySessions query, CancellationToken ct)
    {
        var id = query.Id;
        return new BoolDtoContracts(await sessions.IsActiveAsync(id, ct));
    }
}
