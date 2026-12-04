using Nexid.Common.Cqrs;
using Nexid.Auth.SharedKernel;

namespace Nexid.Audit.Application.Features.Admin.AuditLog;

/// <summary>GET <c>/api/admin/audit/export</c>: Export the audit log.</summary>
public sealed record ExportQueryAuditLog(string? Type, string? Actor, string? Target, AuditOutcomeDomain? Outcome, DateTimeOffset? From, DateTimeOffset? To, string? Search) : IQueryCqrs<OutcomeCqrs>;
