using Microsoft.EntityFrameworkCore;
using Nexid.Audit.Application.Abstractions;

namespace Nexid.Audit.Application.Services;

public sealed class AuditVerifierServices(IAuditDbContextAbstractions db)
{
    /// <summary>Recomputes the whole chain for a tenant; detects edits, deletions, insertions and re-ordering.</summary>
    public async Task<AuditVerificationResultServices> VerifyAsync(Guid tenantId, CancellationToken ct = default)
    {
        var expectedPrevious = AuditChainServices.Genesis;
        long expectedSequence = 1, checkedCount = 0;

        await foreach (var e in db.AuditEvents.IgnoreQueryFilters().AsNoTracking().Where(a => a.TenantId == tenantId).OrderBy(a => a.Sequence)
                           .AsAsyncEnumerable().WithCancellation(ct))
        {
            if (e.Sequence != expectedSequence) return new(false, checkedCount, expectedSequence, $"Sequence gap: expected {expectedSequence}, found {e.Sequence}.");
            if (!string.Equals(e.PreviousHash, expectedPrevious, StringComparison.Ordinal)) return new(false, checkedCount, e.Sequence, "Previous-hash link broken.");
            if (!string.Equals(AuditChainServices.ComputeHash(e), e.Hash, StringComparison.Ordinal)) return new(false, checkedCount, e.Sequence, "Event content does not match its hash.");
            expectedPrevious = e.Hash;
            expectedSequence++;
            checkedCount++;
        }
        return new(true, checkedCount, null, null);
    }
}
