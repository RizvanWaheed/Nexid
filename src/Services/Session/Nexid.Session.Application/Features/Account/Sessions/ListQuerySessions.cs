using Nexid.Common.Cqrs;
using Nexid.Session.Application.Contracts;

namespace Nexid.Session.Application.Features.Account.Sessions;

/// <summary>GET <c>/api/account/sessions</c>: List my sessions.</summary>
public sealed record ListQuerySessions : IQueryCqrs<IEnumerable<SessionViewContracts>>;
