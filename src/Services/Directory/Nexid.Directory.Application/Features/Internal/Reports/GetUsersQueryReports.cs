using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Internal.Reports;

/// <summary>GET <c>/internal/reports/users</c>: Users report data.</summary>
public sealed record GetUsersQueryReports : IQueryCqrs<IEnumerable<UserReportRowContracts>>;
