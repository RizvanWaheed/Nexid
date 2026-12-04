using Nexid.Audit.Application.Services;
using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Auth.SharedKernel;

namespace Nexid.Audit.Application.Features.Admin.AuditLog;

/// <summary>Handles <see cref="VerifyChainQueryAuditLog"/> (GET <c>/api/admin/audit/verify</c>: Verify the audit hash chain).</summary>
public sealed class VerifyChainQueryHandlerAuditLog(ITenantContextTenancy tc, AuditVerifierServices verifier, IAuditPublisherAuditing audit) : IQueryHandlerCqrs<VerifyChainQueryAuditLog, AuditVerificationResultServices>
{
    public async Task<AuditVerificationResultServices> HandleAsync(VerifyChainQueryAuditLog query, CancellationToken ct)
    {
        var result = await verifier.VerifyAsync(tc.Require().Id, ct);
        await audit.RecordAsync(new AuditEntryAuditing("admin.audit.verified", result.Valid ? AuditOutcomeDomain.Success : AuditOutcomeDomain.Failure)
        {
            Data = new { result.Valid, result.EventsChecked, result.FirstInvalidSequence },
        }, ct);
        return result;
    }
}
