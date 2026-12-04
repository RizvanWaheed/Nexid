using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Session.Application.Features.Internal.Sessions;

/// <summary>GET <c>/internal/sessions/{id:guid}/active</c>: Is the session active.</summary>
public sealed record IsActiveQuerySessions(Guid Id) : IQueryCqrs<BoolDtoContracts>;
