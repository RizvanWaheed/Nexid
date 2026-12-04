using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Application.Abstractions;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Domain;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.Saml.Application.Services;

/// <summary>Sign-in with an upstream SAML IdP (Nexid in the SP role). Success yields a first-factor assertion (amr fed, enterprise, saml).</summary>
public sealed class SamlFederationInteractorServices(ISamlDbContextAbstractions db, ISamlCodecAbstractions codec, SigningKeyService keys, SamlAccountResolverServices accounts,
    IAssertionIssuerSecurity assertions, IAuditPublisherAuditing audit, TimeProvider time)
{
    private static readonly TimeSpan ChallengeLifetime = TimeSpan.FromMinutes(10);

    public async Task<(SamlOutboundContracts Outbound, SpChallengeStateContracts State)> StartAsync(TenantInfoTenancy tenant, SamlUrlsContracts urls, Guid identityProviderId, string returnUrl,
        CancellationToken ct)
    {
        tenant.EnsureFeature(PlanFeatureDomain.FederationConnectors);
        var idp = await db.IdentityProviders.AsNoTracking().FirstOrDefaultAsync(i => i.Id == identityProviderId && i.Enabled, ct)
                  ?? throw new NotFoundExceptionDomain("Identity provider");
        var requestId = "_" + Guid.NewGuid().ToString("N");
        var key = await keys.GetActiveAsync(tenant, ct);
        var nameIdFormat = idp.RequestedNameIdFormat == NameIdFormat.Unspecified ? null : SamlUris.For(idp.RequestedNameIdFormat);
        var outbound = codec.WriteAuthnRequest(new SamlAuthnRequestModelContracts(requestId, urls.SpEntityId, idp.SingleSignOnUrl, idp.SingleSignOnBinding, urls.AcsUrl,
            nameIdFormat, idp.SignAuthnRequests, null), key);
        return (outbound, new SpChallengeStateContracts(tenant.Id, idp.Id, requestId, returnUrl, time.GetUtcNow() + ChallengeLifetime));
    }

    public async Task<FederationOutcomeContracts> CompleteAsync(TenantInfoTenancy tenant, SamlUrlsContracts urls, SamlEnvelopeContracts envelope, SpChallengeStateContracts state, CancellationToken ct)
    {
        var idp = await db.IdentityProviders.AsNoTracking().FirstOrDefaultAsync(i => i.Id == state.IdentityProviderId && i.Enabled, ct);
        if (idp is null) return new FederationOutcomeContracts(null, "provider_disabled");

        SamlAssertionResultContracts result;
        try
        {
            var key = await keys.GetActiveAsync(tenant, ct);
            result = codec.ReadResponse(envelope, new SamlResponseExpectationsContracts(idp.EntityId, idp.SigningCertificates, urls.SpEntityId, urls.AcsUrl,
                state.RequestId, idp.RequireSignedAssertions, TimeSpan.FromSeconds(idp.ClockSkewSeconds), time.GetUtcNow()), key);
        }
        catch (SamlProtocolException ex)
        {
            await Failed(idp, ex.Message, ct);
            return new FederationOutcomeContracts(null, ex.SubStatus == SamlStatusCodes.AuthnFailed || ex.Status != SamlStatusCodes.Requester ? "external_denied" : "external_failed");
        }

        // Replay protection across replicas: the assertion id may be consumed once until it expires.
        db.ConsumedAssertions.Add(new ConsumedAssertion { Key = $"{result.Issuer}|{result.AssertionId}", ExpiresAt = result.NotOnOrAfter });
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            await Failed(idp, "assertion replay", ct);
            return new FederationOutcomeContracts(null, "external_failed");
        }

        var (user, error) = await accounts.ResolveAsync(idp, result, ct);
        if (user is null) return new FederationOutcomeContracts(null, error);
        if (user.Status != UserStatusDomain.Active) return new FederationOutcomeContracts(null, "account_inactive");

        await audit.RecordAsync(new AuditEntryAuditing("user.login.federated")
        {
            TargetType = "user", TargetId = user.Id.ToString(), Data = new { provider = idp.DisplayName, protocol = "saml", authnContext = result.AuthnContexts },
        }, ct);
        return new FederationOutcomeContracts(assertions.Issue(user.Id, tenant.Id, ["fed", "enterprise", "saml"], AssertionStageSecurity.First), null);
    }

    private Task Failed(SamlIdentityProvider idp, string reason, CancellationToken ct) =>
        audit.RecordAsync(new AuditEntryAuditing("user.login.failed", AuditOutcomeDomain.Failure) { Data = new { method = "saml", provider = idp.DisplayName, reason } }, ct);
}
