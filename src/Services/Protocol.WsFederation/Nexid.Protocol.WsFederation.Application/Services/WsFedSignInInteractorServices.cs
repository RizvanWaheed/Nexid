using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.WsFederation.Application.Abstractions;
using Nexid.Protocol.WsFederation.Application.Contracts;
using Nexid.Protocol.WsFederation.Domain;
using Nexid.Auth.SharedKernel;

namespace Nexid.Protocol.WsFederation.Application.Services;

/// <summary>WS-Federation passive sign-in (wsignin1.0): policy decision, then a signed SAML token posted to the registered wreply.</summary>
public sealed class WsFedSignInInteractorServices(IWsFedDbContextAbstractions db, IWsFedTokenWriterAbstractions writer, WsFedSigningKeyService keys, IAppRegistryClientClientContracts apps,
    IAuditPublisherAuditing audit, TimeProvider time)
{
    private static readonly IReadOnlyList<string> Scopes = ["openid", "profile", "email", "roles", "groups"];

    /// <param name="freshnessSatisfiedAfter">Time the request first arrived; an authentication after it satisfies wfresh.</param>
    public async Task<WsFedOutcomeContracts> SignInAsync(TenantInfoTenancy tenant, WsFedUrlsContracts urls, WsFedSignInRequestContracts request, WsFedSessionContracts? session,
        DateTimeOffset freshnessSatisfiedAfter, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(request.Realm)) return WsFedOutcomeContracts.Fail("The request has no wtrealm.");
        var rp = await db.RelyingParties.AsNoTracking().FirstOrDefaultAsync(r => r.Realm == request.Realm, ct);
        if (rp is null) return WsFedOutcomeContracts.Fail($"Unknown relying party '{request.Realm}'.");
        var reply = rp.ResolveReply(request.Reply);
        if (reply is null) return WsFedOutcomeContracts.Fail("The wreply address is not registered for this relying party.");
        var app = await apps.GetAsync(rp.ApplicationId, ct);
        if (app is not { Enabled: true }) return WsFedOutcomeContracts.Fail("The application is not available.");

        var signedIn = session is not null && session.TenantId == tenant.Id && !session.ActingOnChildTenant;
        if (!signedIn) return new WsFedOutcomeContracts(WsFedOutcomeKindContracts.Login, ApplicationId: app.Id);
        var now = time.GetUtcNow();
        if (request.FreshMinutes is int fresh && session!.AuthTime is var at && (at is null || at < freshnessSatisfiedAfter && at.Value.AddMinutes(fresh) < now))
            return new WsFedOutcomeContracts(WsFedOutcomeKindContracts.ForcedLogin, ApplicationId: app.Id);

        var decision = await apps.DecideAsync(app.Id, new AppPolicyRequestContracts(session!.UserId, session.Amr, Scopes, WsFedAuthMethods.RequestsMfa(request.AuthMethod)), ct);
        switch (decision.Outcome)
        {
            case PolicyOutcomesContracts.LoginRequired: return new WsFedOutcomeContracts(WsFedOutcomeKindContracts.ForcedLogin, ApplicationId: app.Id);
            case PolicyOutcomesContracts.MfaRequired: return new WsFedOutcomeContracts(WsFedOutcomeKindContracts.Mfa, ApplicationId: app.Id);
            case not PolicyOutcomesContracts.Allow:
                await audit.RecordAsync(new AuditEntryAuditing("wsfed.signin.denied", AuditOutcomeDomain.Failure)
                {
                    TargetType = "application", TargetId = app.Id.ToString(), Data = new { reason = decision.Reason, rp.Realm },
                }, ct);
                return WsFedOutcomeContracts.Fail(decision.Reason == "not_assigned" ? "You are not assigned to this application." : "Access to this application is denied.");
        }

        var claims = decision.Claims.Where(c => c.IdToken && !ClaimTypeUrisDomain.IsInternal(c.Type) && c.Values.Count > 0)
            .Select(c => new WsFedClaimContracts(ClaimTypeUrisDomain.For(c.Type)?.Microsoft ?? c.Type, c.Values)).ToList();
        var nameId = decision.Claims.FirstOrDefault(c => c.Type == rp.NameIdClaim)?.Values.FirstOrDefault()
                     ?? decision.Claims.First(c => c.Type == "sub").Values[0];
        var nameIdFormat = rp.NameIdClaim == "email" ? "urn:oasis:names:tc:SAML:1.1:nameid-format:emailAddress"
            : rp.NameIdClaim == "sub" ? "urn:oasis:names:tc:SAML:2.0:nameid-format:persistent" : "urn:oasis:names:tc:SAML:1.1:nameid-format:unspecified";
        var model = new WsFedTokenModelContracts(urls.Issuer, rp.Realm, rp.TokenType, nameId, nameIdFormat, session.AuthTime ?? now,
            rp.TokenType == WsFedTokenType.Saml11 ? WsFedAuthMethods.Saml11(session.Amr) : WsFedAuthMethods.Saml20(session.Amr), claims,
            TimeSpan.FromMinutes(rp.TokenLifetimeMinutes));
        var wresult = writer.WriteSignInResponse(model, await keys.GetActiveAsync(tenant, ct));

        if (session.SessionId is Guid sid && !await db.Participations.AnyAsync(p => p.SessionId == sid && p.RelyingPartyId == rp.Id, ct))
            db.Participations.Add(new WsFedParticipation
            {
                TenantId = tenant.Id, SessionId = sid, UserId = session.UserId, RelyingPartyId = rp.Id, ReplyUrl = reply, CreatedAt = now,
            });
        audit.Enqueue(new AuditEntryAuditing("wsfed.signin.succeeded")
        {
            TargetType = "application", TargetId = app.Id.ToString(), Data = new { rp.Realm, tokenType = rp.TokenType.ToString(), amr = session.Amr },
        });
        await db.SaveChangesAsync(ct);

        var fields = new Dictionary<string, string> { ["wa"] = "wsignin1.0", ["wresult"] = wresult };
        if (!string.IsNullOrEmpty(request.Context)) fields["wctx"] = request.Context;
        return new WsFedOutcomeContracts(WsFedOutcomeKindContracts.Respond, reply, fields, app.Id);
    }
}
