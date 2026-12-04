using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.AppRegistry.Application.Features.Internal.Reports;

/// <summary>GET <c>/internal/reports/applications-mfa</c>: Get applications MFA.</summary>
public sealed record GetApplicationsMfaQueryReports : IQueryCqrs<CountDtoContracts>;
