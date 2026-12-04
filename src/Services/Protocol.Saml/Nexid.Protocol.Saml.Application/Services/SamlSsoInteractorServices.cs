using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Application.Abstractions;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Domain;
using Nexid.Auth.SharedKernel;

namespace Nexid.Protocol.Saml.Application.Services;

/// <summary>
/// SAML 2.0 Web Browser SSO, IdP role (SP-initiated and IdP-initiated). Until the AuthnRequest is authenticated and a
/// registered ACS is selected, errors are shown to the user; after that they are returned to the SP as SAML status.
/// </summary>
public sealed class SamlSsoInteractorServices(ISamlDbContextAbstractions db, ISamlCodecAbstractions codec, SigningKeyService keys, IAppRegistryClientClientContracts apps, IAuditPublisherAuditing audit,
    TimeProvider time)
{
    private const string PostBinding = "urn:oasis:names:tc:SAML:2.0:bindings:HTTP-POST";
    private static readonly TimeSpan MaxRequestAge = TimeSpan.FromMinutes(10);

    public async Task<SsoOutcomeContracts> AuthnRequestAsync(TenantInfoTenancy tenant, SamlUrlsContracts urls, SamlEnvelopeContracts envelope, DateTimeOffset receivedAt, SessionFactsContracts? session,
        CancellationToken ct)
    {
        SamlAuthnRequestContracts request;
        try
        {
            request = codec.ReadAuthnRequest(envelope);
        }
        catch (SamlProtocolException ex)
        {
            return SsoOutcomeContracts.Fail(ex.Message);
        }

        var sp = await db.ServiceProviders.AsNoTracking().FirstOrDefaultAsync(s => s.EntityId == request.Issuer, ct);
        if (sp is null) return SsoOutcomeContracts.Fail($"Unknown service provider '{request.Issuer}'.");
        var app = await apps.GetAsync(sp.ApplicationId, ct);
        if (app is not { Enabled: true }) return SsoOutcomeContracts.Fail("The application is not available.");

        if ((sp.RequireSignedRequests || request.HasSignature) && !codec.VerifySignature(envelope, sp.SigningCertificates))
        {
            await AuditFailure(app.Id, "invalid_request_signature", request.Issuer, ct);
            return SsoOutcomeContracts.Fail("The AuthnRequest signature is missing or invalid.");
        }
        if (request.Destination is not null && !string.Equals(request.Destination, urls.SsoUrl, StringComparison.Ordinal))
            return SsoOutcomeContracts.Fail("The AuthnRequest was sent to a different destination.");
        var now = time.GetUtcNow();
        if (request.IssueInstant is { } issued && (issued < now - MaxRequestAge || issued > now + TimeSpan.FromMinutes(3)))
            return SsoOutcomeContracts.Fail("The AuthnRequest has expired; return to the application and try again.");

        AcsEndpoint acs;
        try
        {
            acs = sp.ResolveAcs(request.AcsUrl, request.AcsIndex);
        }
        catch (SamlProtocolException ex)
        {
            return SsoOutcomeContracts.Fail(ex.Message);
        }

        // From here on the requester is authenticated and the ACS is trusted: answer with SAML status codes.
        if (request.ProtocolBinding is { } binding && binding != PostBinding)
            return await StatusAsync(tenant, urls, sp, acs, request.Id, envelope.RelayState, SamlStatusCodes.Requester, SamlStatusCodes.RequestUnsupported,
                "Only the HTTP-POST binding is supported for responses.", ct);
        if (request.NameIdFormat is { } wanted && SamlUris.Parse(wanted) is var format && format != NameIdFormat.Unspecified && format != sp.NameIdFormat)
            return await StatusAsync(tenant, urls, sp, acs, request.Id, envelope.RelayState, SamlStatusCodes.Requester, SamlStatusCodes.InvalidNameIdPolicy,
                "The requested NameID format is not configured for this service provider.", ct);

        var signedIn = session is not null && session.TenantId == tenant.Id && !session.ActingOnChildTenant;
        // ForceAuthn is satisfied by an authentication that happened after the request arrived (i.e. the re-login it caused).
        var forceSatisfied = !request.ForceAuthn || session?.AuthTime is { } at && at >= receivedAt;
        if (!signedIn || !forceSatisfied)
            return request.IsPassive
                ? await StatusAsync(tenant, urls, sp, acs, request.Id, envelope.RelayState, SamlStatusCodes.Responder, SamlStatusCodes.NoPassive,
                    "The user is not signed in.", ct)
                : new SsoOutcomeContracts(signedIn ? SsoOutcomeKindContracts.ForcedLogin : SsoOutcomeKindContracts.Login, ApplicationId: app.Id);

        return await IssueAsync(tenant, urls, sp, app, acs, session!, request.Id, envelope.RelayState, request.IsPassive, request.RequestedAuthnContexts, ct);
    }

    public async Task<SsoOutcomeContracts> IdpInitiatedAsync(TenantInfoTenancy tenant, SamlUrlsContracts urls, Guid applicationId, string? relayState, SessionFactsContracts? session,
        CancellationToken ct)
    {
        var sp = await db.ServiceProviders.AsNoTracking().FirstOrDefaultAsync(s => s.ApplicationId == applicationId, ct);
        if (sp is null) return SsoOutcomeContracts.Fail("This application is not configured for SAML.");
        if (!sp.AllowIdpInitiated) return SsoOutcomeContracts.Fail("This application only supports sign-in started at the application.");
        var app = await apps.GetAsync(applicationId, ct);
        if (app is not { Enabled: true }) return SsoOutcomeContracts.Fail("The application is not available.");
        if (session is null || session.TenantId != tenant.Id || session.ActingOnChildTenant) return new SsoOutcomeContracts(SsoOutcomeKindContracts.Login, ApplicationId: app.Id);

        var acs = sp.ResolveAcs(null, null);
        return await IssueAsync(tenant, urls, sp, app, acs, session, null, relayState ?? sp.DefaultRelayState, false, [], ct);
    }

    private async Task<SsoOutcomeContracts> IssueAsync(TenantInfoTenancy tenant, SamlUrlsContracts urls, SamlServiceProvider sp, ApplicationInfoDtoContracts app, AcsEndpoint acs,
        SessionFactsContracts session, string? inResponseTo, string? relayState, bool passive, IReadOnlyList<string> requestedContexts, CancellationToken ct)
    {
        var decision = await apps.DecideAsync(app.Id, new AppPolicyRequestContracts(session.UserId, session.Amr, AssertionClaimsServices.Scopes,
            SamlAuthnContexts.RequestsMfa(requestedContexts)), ct);
        switch (decision.Outcome)
        {
            case PolicyOutcomesContracts.LoginRequired:
                return passive
                    ? await StatusAsync(tenant, urls, sp, acs, inResponseTo, relayState, SamlStatusCodes.Responder, SamlStatusCodes.NoPassive, "Sign-in required.", ct)
                    : new SsoOutcomeContracts(SsoOutcomeKindContracts.ForcedLogin, ApplicationId: app.Id);
            case PolicyOutcomesContracts.MfaRequired:
                return passive
                    ? await StatusAsync(tenant, urls, sp, acs, inResponseTo, relayState, SamlStatusCodes.Responder, SamlStatusCodes.NoAuthnContext, "MFA required.", ct)
                    : new SsoOutcomeContracts(SsoOutcomeKindContracts.Mfa, ApplicationId: app.Id);
            case not PolicyOutcomesContracts.Allow:
                await AuditFailure(app.Id, decision.Reason ?? "denied", sp.EntityId, ct);
                return await StatusAsync(tenant, urls, sp, acs, inResponseTo, relayState, SamlStatusCodes.Responder, SamlStatusCodes.RequestDenied,
                    decision.Reason == "not_assigned" ? "You are not assigned to this application." : "Access to this application is denied.", ct);
        }

        (string Value, string Format) nameId;
        try
        {
            nameId = AssertionClaimsServices.NameId(sp, decision.Claims);
        }
        catch (SamlProtocolException ex)
        {
            return await StatusAsync(tenant, urls, sp, acs, inResponseTo, relayState, ex.Status, ex.SubStatus, ex.Message, ct);
        }

        var sessionIndex = "_" + Guid.NewGuid().ToString("N");
        var now = time.GetUtcNow();
        var assertion = new SamlAssertionModelContracts(nameId.Value, nameId.Format, sp.EntityId, acs.Url, session.AuthTime ?? now, sessionIndex,
            SamlAuthnContexts.For(session.Amr, requestedContexts), AssertionClaimsServices.Attributes(decision.Claims, sp.AttributeProfile),
            TimeSpan.FromMinutes(sp.AssertionLifetimeMinutes));

        if (session.SessionId is Guid sid)
            db.Participations.Add(new SamlParticipation
            {
                TenantId = tenant.Id, SessionId = sid, UserId = session.UserId, ServiceProviderId = sp.Id, NameId = nameId.Value, NameIdFormat = nameId.Format,
                SessionIndex = sessionIndex, CreatedAt = now,
            });
        audit.Enqueue(new AuditEntryAuditing("saml.sso.succeeded")
        {
            TargetType = "application", TargetId = app.Id.ToString(),
            Data = new { sp = sp.EntityId, idpInitiated = inResponseTo is null, nameIdFormat = nameId.Format, amr = session.Amr },
        });
        await db.SaveChangesAsync(ct);

        var key = await keys.GetActiveAsync(tenant, ct);
        var outbound = codec.WriteResponse(new SamlResponseModelContracts(urls.IdpEntityId, acs.Url, inResponseTo, relayState, SamlStatusCodes.Success, null, null,
            assertion, sp.SignResponse, sp.SignAssertion, sp.EncryptAssertion ? sp.EncryptionCertificate : null), key);
        return new SsoOutcomeContracts(SsoOutcomeKindContracts.Respond, outbound, app.Id);
    }

    private async Task<SsoOutcomeContracts> StatusAsync(TenantInfoTenancy tenant, SamlUrlsContracts urls, SamlServiceProvider sp, AcsEndpoint acs, string? inResponseTo, string? relayState,
        string status, string? subStatus, string message, CancellationToken ct)
    {
        var key = await keys.GetActiveAsync(tenant, ct);
        var outbound = codec.WriteResponse(new SamlResponseModelContracts(urls.IdpEntityId, acs.Url, inResponseTo, relayState, status, subStatus, message, null,
            true, false, null), key);
        return new SsoOutcomeContracts(SsoOutcomeKindContracts.Respond, outbound, sp.ApplicationId);
    }

    private Task AuditFailure(Guid appId, string reason, string sp, CancellationToken ct) =>
        audit.RecordAsync(new AuditEntryAuditing("saml.sso.denied", AuditOutcomeDomain.Failure)
        {
            TargetType = "application", TargetId = appId.ToString(), Data = new { reason, sp },
        }, ct);
}
