using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.AppRegistry.Application.Features.Internal.Reports;

/// <summary>GET <c>/internal/reports/applications</c>: Applications report data.</summary>
public sealed record GetApplicationsQueryReports : IQueryCqrs<CountDtoContracts>;
