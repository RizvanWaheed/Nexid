using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Protocol.WsFederation.Application.Abstractions;
using Nexid.Protocol.WsFederation.Application.Contracts;

namespace Nexid.Protocol.WsFederation.Application.Services;

/// <summary>wsignout1.0: ends the Nexid session and returns the RPs to notify with wsignoutcleanup1.0.</summary>
public sealed class WsFedSignOutService(IWsFedDbContextAbstractions db, ISessionClientClientContracts sessions, IAuditPublisherAuditing audit)
{
    public async Task<WsFedSignOutPlanContracts> SignOutAsync(Guid? sessionId, string? realm, string? reply, string fallback, CancellationToken ct)
    {
        // wreply is honoured only if registered for the requesting RP (open-redirect protection).
        var target = fallback;
        if (!string.IsNullOrEmpty(realm) && !string.IsNullOrEmpty(reply)
            && await db.RelyingParties.AsNoTracking().FirstOrDefaultAsync(r => r.Realm == realm, ct) is { } rp
            && rp.ReplyUrls.Any(u => reply.StartsWith(new Uri(u).GetLeftPart(UriPartial.Authority) + "/", StringComparison.Ordinal) || u == reply))
            target = reply;

        if (sessionId is not Guid sid) return new WsFedSignOutPlanContracts([], target);
        await sessions.RevokeAsync(sid, "wsfed_signout", ct);
        var participations = await db.Participations.Where(p => p.SessionId == sid).ToListAsync(ct);
        db.Participations.RemoveRange(participations);
        audit.Enqueue(new AuditEntryAuditing("wsfed.signout") { Data = new { realm, relyingParties = participations.Count } });
        await db.SaveChangesAsync(ct);
        var cleanup = participations.Select(p => p.ReplyUrl).Distinct()
            .Select(u => u + (u.Contains('?') ? "&" : "?") + "wa=wsignoutcleanup1.0").ToList();
        return new WsFedSignOutPlanContracts(cleanup, target);
    }
}
