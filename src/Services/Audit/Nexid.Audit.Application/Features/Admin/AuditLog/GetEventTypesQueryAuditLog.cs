using Nexid.Common.Cqrs;

namespace Nexid.Audit.Application.Features.Admin.AuditLog;

/// <summary>GET <c>/api/admin/audit/event-types</c>: List event types.</summary>
public sealed record GetEventTypesQueryAuditLog : IQueryCqrs<List<string>>;
