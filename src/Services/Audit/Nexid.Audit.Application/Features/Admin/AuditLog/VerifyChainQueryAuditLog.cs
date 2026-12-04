using Nexid.Audit.Application.Services;
using Nexid.Common.Cqrs;

namespace Nexid.Audit.Application.Features.Admin.AuditLog;

/// <summary>GET <c>/api/admin/audit/verify</c>: Verify the audit hash chain.</summary>
public sealed record VerifyChainQueryAuditLog : IQueryCqrs<AuditVerificationResultServices>;
