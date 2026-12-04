using Nexid.Common.Cqrs;
using Nexid.Session.Application.Contracts;

namespace Nexid.Session.Application.Features.Admin.Sessions;

/// <summary>GET <c>/api/admin/sessions</c>: List sessions.</summary>
public sealed record ListQuerySessions(Guid? UserId) : IQueryCqrs<IEnumerable<SessionViewContracts>>;
