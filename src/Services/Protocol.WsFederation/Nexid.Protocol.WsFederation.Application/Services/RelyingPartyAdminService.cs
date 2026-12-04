using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.WsFederation.Application.Abstractions;
using Nexid.Protocol.WsFederation.Application.Contracts;
using Nexid.Protocol.WsFederation.Domain;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.WsFederation.Application.Services;

public sealed class RelyingPartyAdminService(IWsFedDbContextAbstractions db, IWsFedTokenWriterAbstractions writer, WsFedSigningKeyService keys, IAppRegistryClientClientContracts apps,
    ITenantContextTenancy tenantContext, IAuditPublisherAuditing audit, TimeProvider time)
{
    public async Task<RelyingPartyViewContracts?> GetAsync(Guid applicationId, WsFedUrlsContracts urls, CancellationToken ct)
    {
        var rp = await db.RelyingParties.AsNoTracking().FirstOrDefaultAsync(r => r.ApplicationId == applicationId, ct);
        return rp is null ? null : await ViewAsync(rp, urls, ct);
    }

    public async Task<RelyingPartyViewContracts> SaveAsync(Guid applicationId, RelyingPartyInputContracts input, WsFedUrlsContracts urls, CancellationToken ct)
    {
        var app = await apps.GetAsync(applicationId, ct) ?? throw new NotFoundExceptionDomain("Application");
        if (app.Protocol != AppProtocolDomain.WsFederation) throw new ConflictExceptionDomain($"This application uses {app.Protocol}.");
        var rp = await db.RelyingParties.FirstOrDefaultAsync(r => r.ApplicationId == applicationId, ct);
        var created = rp is null;
        rp ??= db.RelyingParties.Add(new WsFedRelyingParty { TenantId = tenantContext.Require().Id, ApplicationId = applicationId, Realm = input.Realm }).Entity;
        rp.Realm = input.Realm.Trim();
        rp.ReplyUrls = input.ReplyUrls.Where(u => !string.IsNullOrWhiteSpace(u)).Select(u => u.Trim()).Distinct().ToList();
        rp.TokenType = input.TokenType;
        rp.NameIdClaim = input.NameIdClaim;
        rp.TokenLifetimeMinutes = input.TokenLifetimeMinutes;
        rp.UpdatedAt = time.GetUtcNow();
        rp.Validate();
        if (await db.RelyingParties.AnyAsync(r => r.Id != rp.Id && r.Realm == rp.Realm, ct))
            throw new ConflictExceptionDomain($"Realm '{rp.Realm}' is already used by another application.");

        await apps.SetProtocolKeyAsync(applicationId, new SetProtocolKeyRequestContracts(AppProtocolDomain.WsFederation, rp.Realm), ct);
        audit.Enqueue(new AuditEntryAuditing(created ? "admin.app.wsfed_registered" : "admin.app.wsfed_updated")
        {
            TargetType = "application", TargetId = applicationId.ToString(), Data = new { rp.Realm, rp.ReplyUrls, tokenType = rp.TokenType.ToString() },
        });
        await db.SaveChangesAsync(ct);
        return await ViewAsync(rp, urls, ct);
    }

    public async Task DeleteForApplicationAsync(Guid applicationId, CancellationToken ct)
    {
        var rp = await db.RelyingParties.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.ApplicationId == applicationId, ct);
        if (rp is null) return;
        db.Participations.RemoveRange(db.Participations.IgnoreQueryFilters().Where(p => p.RelyingPartyId == rp.Id));
        db.RelyingParties.Remove(rp);
        await db.SaveChangesAsync(ct);
    }

    private async Task<RelyingPartyViewContracts> ViewAsync(WsFedRelyingParty rp, WsFedUrlsContracts urls, CancellationToken ct) =>
        new(rp.Id, rp.ApplicationId, new RelyingPartyInputContracts(rp.Realm, rp.ReplyUrls, rp.TokenType, rp.NameIdClaim, rp.TokenLifetimeMinutes),
            urls.Issuer, urls.PassiveEndpoint, urls.MetadataUrl,
            (await keys.GetPublishedAsync(tenantContext.Require(), ct)).Select(writer.Thumbprint).ToList());
}
