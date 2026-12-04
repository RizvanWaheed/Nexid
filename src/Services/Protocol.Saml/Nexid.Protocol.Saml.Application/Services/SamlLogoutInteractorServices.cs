using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Application.Abstractions;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Domain;

namespace Nexid.Protocol.Saml.Application.Services;

/// <summary>
/// Single Logout, IdP role. A LogoutRequest from one SP (or a logout started in the Nexid portal) ends the Nexid session and
/// walks the browser through every other participating SP that has a SingleLogoutService, then answers the originator.
/// </summary>
public sealed class SamlLogoutInteractorServices(ISamlDbContextAbstractions db, ISamlCodecAbstractions codec, SigningKeyService keys, ISessionClientClientContracts sessions, IAuditPublisherAuditing audit,
    TimeProvider time)
{
    private static readonly TimeSpan ChainLifetime = TimeSpan.FromMinutes(10);

    public async Task<LogoutOutcomeContracts> HandleAsync(TenantInfoTenancy tenant, SamlUrlsContracts urls, SamlEnvelopeContracts envelope, CancellationToken ct)
    {
        SamlLogoutMessageContracts message;
        try
        {
            message = codec.ReadLogoutMessage(envelope);
        }
        catch (SamlProtocolException ex)
        {
            return new LogoutOutcomeContracts(null, ex.Message);
        }

        var sp = await db.ServiceProviders.AsNoTracking().FirstOrDefaultAsync(s => s.EntityId == message.Issuer, ct);
        if (sp is null) return new LogoutOutcomeContracts(null, $"Unknown service provider '{message.Issuer}'.");
        // Logout messages must be signed whenever the SP has registered a key (an unsigned request could log users out).
        if ((sp.SigningCertificates.Count > 0 || message.HasSignature) && !codec.VerifySignature(envelope, sp.SigningCertificates))
            return new LogoutOutcomeContracts(null, "The logout message signature is missing or invalid.");
        if (message.Destination is not null && !string.Equals(message.Destination, urls.SloUrl, StringComparison.Ordinal))
            return new LogoutOutcomeContracts(null, "The logout message was sent to a different destination.");

        return message.IsRequest
            ? await RequestAsync(tenant, urls, sp, message, envelope.RelayState, ct)
            : await ResponseAsync(tenant, urls, message, envelope.RelayState, ct);
    }

    /// <summary>Logout started in the Nexid portal: ends the session and logs out of every participating SP.</summary>
    public async Task<LogoutOutcomeContracts> StartAsync(TenantInfoTenancy tenant, SamlUrlsContracts urls, Guid sessionId, string returnUrl, CancellationToken ct)
    {
        await sessions.RevokeAsync(sessionId, "user_logout", ct);
        var chain = new SamlLogoutChain { TenantId = tenant.Id, ReturnUrl = returnUrl, ExpiresAt = time.GetUtcNow() + ChainLifetime };
        chain.Pending = await PendingAsync([sessionId], excludeSp: null, ct);
        db.LogoutChains.Add(chain);
        await db.SaveChangesAsync(ct);
        return await NextAsync(tenant, urls, chain, ct);
    }

    private async Task<LogoutOutcomeContracts> RequestAsync(TenantInfoTenancy tenant, SamlUrlsContracts urls, SamlServiceProvider sp, SamlLogoutMessageContracts request, string? relayState,
        CancellationToken ct)
    {
        if (sp.SingleLogoutUrl is null) return new LogoutOutcomeContracts(null, "The service provider has no SingleLogoutService to answer to.");

        var own = await db.Participations
            .Where(p => p.ServiceProviderId == sp.Id && p.NameId == request.NameId)
            .ToListAsync(ct);
        if (request.SessionIndexes.Count > 0) own = own.Where(p => request.SessionIndexes.Contains(p.SessionIndex)).ToList();
        var sessionIds = own.Select(p => p.SessionId).Distinct().ToList();
        foreach (var sid in sessionIds) await sessions.RevokeAsync(sid, "saml_slo", ct);
        db.Participations.RemoveRange(own);

        var chain = new SamlLogoutChain
        {
            TenantId = tenant.Id, OriginServiceProviderId = sp.Id, OriginRequestId = request.Id, OriginRelayState = relayState,
            ExpiresAt = time.GetUtcNow() + ChainLifetime,
        };
        chain.Pending = await PendingAsync(sessionIds, sp.Id, ct);
        db.LogoutChains.Add(chain);
        audit.Enqueue(new AuditEntryAuditing("saml.slo.requested")
        {
            TargetType = "application", TargetId = sp.ApplicationId.ToString(), Data = new { sp = sp.EntityId, sessions = sessionIds.Count, propagate = chain.Pending.Count },
        });
        await db.SaveChangesAsync(ct);
        return await NextAsync(tenant, urls, chain, ct);
    }

    private async Task<LogoutOutcomeContracts> ResponseAsync(TenantInfoTenancy tenant, SamlUrlsContracts urls, SamlLogoutMessageContracts response, string? relayState, CancellationToken ct)
    {
        if (!Guid.TryParseExact(relayState, "N", out var chainId)) return new LogoutOutcomeContracts(null, "Unexpected LogoutResponse.");
        var chain = await db.LogoutChains.FirstOrDefaultAsync(c => c.Id == chainId, ct);
        if (chain is null || chain.ExpiresAt < time.GetUtcNow() || chain.CurrentRequestId != response.InResponseTo)
            return new LogoutOutcomeContracts(null, "The logout has expired.");
        if (response.Status != SamlStatusCodes.Success) chain.Partial = true;
        return await NextAsync(tenant, urls, chain, ct);
    }

    private async Task<List<Guid>> PendingAsync(IReadOnlyCollection<Guid> sessionIds, Guid? excludeSp, CancellationToken ct)
    {
        if (sessionIds.Count == 0) return [];
        var withSlo = await db.ServiceProviders.Where(s => s.SingleLogoutUrl != null).Select(s => s.Id).ToListAsync(ct);
        var all = await db.Participations.Where(p => sessionIds.Contains(p.SessionId)).ToListAsync(ct);
        // Participations of SPs without SLO cannot be notified: drop them now.
        db.Participations.RemoveRange(all.Where(p => !withSlo.Contains(p.ServiceProviderId) || p.ServiceProviderId == excludeSp));
        return all.Where(p => withSlo.Contains(p.ServiceProviderId) && p.ServiceProviderId != excludeSp).Select(p => p.Id).ToList();
    }

    private async Task<LogoutOutcomeContracts> NextAsync(TenantInfoTenancy tenant, SamlUrlsContracts urls, SamlLogoutChain chain, CancellationToken ct)
    {
        var key = await keys.GetActiveAsync(tenant, ct);
        while (chain.Pending.Count > 0)
        {
            var participationId = chain.Pending[0];
            chain.Pending = chain.Pending.Skip(1).ToList();
            var participation = await db.Participations.FirstOrDefaultAsync(p => p.Id == participationId, ct);
            if (participation is null) continue;
            db.Participations.Remove(participation);
            var sp = await db.ServiceProviders.AsNoTracking().FirstOrDefaultAsync(s => s.Id == participation.ServiceProviderId, ct);
            if (sp?.SingleLogoutUrl is null)
            {
                chain.Partial = true;
                continue;
            }

            var requestId = "_" + Guid.NewGuid().ToString("N");
            chain.CurrentRequestId = requestId;
            await db.SaveChangesAsync(ct);
            return new LogoutOutcomeContracts(codec.WriteLogoutRequest(new SamlLogoutRequestModelContracts(requestId, urls.IdpEntityId, sp.SingleLogoutUrl, sp.SingleLogoutBinding,
                participation.NameId, participation.NameIdFormat, participation.SessionIndex, chain.Id.ToString("N")), key));
        }

        db.LogoutChains.Remove(chain);
        await db.SaveChangesAsync(ct);
        if (chain.OriginServiceProviderId is not Guid originId) return new LogoutOutcomeContracts(SamlOutboundContracts.Redirect(chain.ReturnUrl ?? "/login?loggedOut=1"));

        var origin = await db.ServiceProviders.AsNoTracking().FirstOrDefaultAsync(s => s.Id == originId, ct);
        if (origin?.SingleLogoutUrl is null) return new LogoutOutcomeContracts(SamlOutboundContracts.Redirect("/login?loggedOut=1"));
        return new LogoutOutcomeContracts(codec.WriteLogoutResponse(new SamlLogoutResponseModelContracts(urls.IdpEntityId, origin.SingleLogoutUrl, origin.SingleLogoutBinding,
            chain.OriginRequestId!, chain.Partial ? SamlStatusCodes.PartialLogout : SamlStatusCodes.Success, chain.OriginRelayState), key));
    }
}
