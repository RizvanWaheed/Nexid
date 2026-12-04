using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Session.Application.Features.Internal.Reports;

/// <summary>GET <c>/internal/reports/active-sessions</c>: List active sessions.</summary>
public sealed record GetActiveSessionsQueryReports : IQueryCqrs<CountDtoContracts>;
