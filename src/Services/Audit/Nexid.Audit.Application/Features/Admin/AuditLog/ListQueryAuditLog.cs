using Nexid.Audit.Application.Contracts;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.SharedKernel;

namespace Nexid.Audit.Application.Features.Admin.AuditLog;

/// <summary>GET <c>/api/admin/audit</c>: Search the audit log.</summary>
public sealed record ListQueryAuditLog(string? Type, string? Actor, string? Target, AuditOutcomeDomain? Outcome, DateTimeOffset? From, DateTimeOffset? To, string? Search, int? Page, int? PageSize) : IQueryCqrs<PagedContracts<AuditRowContracts>>;
