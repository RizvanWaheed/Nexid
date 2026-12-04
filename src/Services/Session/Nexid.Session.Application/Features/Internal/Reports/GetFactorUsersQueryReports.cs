using Nexid.Common.Cqrs;

namespace Nexid.Session.Application.Features.Internal.Reports;

/// <summary>GET <c>/internal/reports/factor-users</c>: List factor users.</summary>
public sealed record GetFactorUsersQueryReports(string Method) : IQueryCqrs<List<Guid>>;
