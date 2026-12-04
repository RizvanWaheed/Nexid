using Nexid.Common.Cqrs;
using Nexid.Session.Application.Contracts;

namespace Nexid.Session.Application.Features.Public.Sessions;

/// <summary>POST <c>/api/session/pending</c>: Get the pending sign-in state.</summary>
public sealed record GetPendingQuerySessions(PendingStatusRequestContracts Req) : IQueryCqrs<PendingStatusResponseContracts>;
