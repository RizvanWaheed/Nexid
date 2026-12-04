using Nexid.Common.Cqrs;

namespace Nexid.Session.Application.Features.Internal.Reports;

/// <summary>GET <c>/internal/reports/mfa-users</c>: List MFA users.</summary>
public sealed record GetMfaUsersQueryReports : IQueryCqrs<List<Guid>>;
