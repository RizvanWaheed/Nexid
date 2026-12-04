using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Application.Abstractions;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Domain;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.Saml.Application.Services;

/// <summary>SAML settings of App Registry applications whose protocol is SAML.</summary>
public sealed class ServiceProviderAdminService(ISamlDbContextAbstractions db, ISamlCodecAbstractions codec, ICertificateFactoryAbstractions certificates, IMetadataFetcherAbstractions fetcher,
    SigningKeyService keys, IAppRegistryClientClientContracts apps, ITenantContextTenancy tenantContext, IAuditPublisherAuditing audit, TimeProvider time)
{
    public async Task<ServiceProviderViewContracts?> GetAsync(Guid applicationId, SamlUrlsContracts urls, CancellationToken ct)
    {
        var sp = await db.ServiceProviders.AsNoTracking().FirstOrDefaultAsync(s => s.ApplicationId == applicationId, ct);
        var idp = await IdpEndpointsAsync(urls, ct);
        return sp is null ? null : new ServiceProviderViewContracts(sp.Id, sp.ApplicationId, ToInput(sp), CertViews(sp), idp);
    }

    public async Task<IdpEndpointsViewContracts> IdpEndpointsAsync(SamlUrlsContracts urls, CancellationToken ct) =>
        new(urls.IdpEntityId, urls.IdpEntityId, urls.SsoUrl, urls.SloUrl, urls.SpEntityId, urls.AcsUrl, await keys.ListAsync(tenantContext.Require(), ct));

    public async Task<ServiceProviderViewContracts> SaveAsync(Guid applicationId, ServiceProviderInputContracts input, SamlUrlsContracts urls, CancellationToken ct)
    {
        var app = await apps.GetAsync(applicationId, ct) ?? throw new NotFoundExceptionDomain("Application");
        if (app.Protocol != AppProtocolDomain.Saml) throw new ConflictExceptionDomain($"This application uses {app.Protocol}.");

        var sp = await db.ServiceProviders.FirstOrDefaultAsync(s => s.ApplicationId == applicationId, ct);
        var created = sp is null;
        sp ??= db.ServiceProviders.Add(new SamlServiceProvider { TenantId = tenantContext.Require().Id, ApplicationId = applicationId, EntityId = input.EntityId }).Entity;
        Apply(sp, input);
        if (await db.ServiceProviders.AnyAsync(s => s.Id != sp.Id && s.EntityId == sp.EntityId, ct))
            throw new ConflictExceptionDomain($"Entity id '{sp.EntityId}' is already used by another application.");

        await apps.SetProtocolKeyAsync(applicationId, new SetProtocolKeyRequestContracts(AppProtocolDomain.Saml, sp.EntityId), ct);
        audit.Enqueue(new AuditEntryAuditing(created ? "admin.app.saml_registered" : "admin.app.saml_updated")
        {
            TargetType = "application", TargetId = applicationId.ToString(),
            Data = new { sp.EntityId, acs = sp.AssertionConsumerServices.Select(a => a.Url), sp.NameIdFormat, sp.EncryptAssertion, sp.AllowIdpInitiated },
        });
        await db.SaveChangesAsync(ct);
        return (await GetAsync(applicationId, urls, ct))!;
    }

    /// <summary>Builds settings from SP metadata (without saving) so the administrator can review them.</summary>
    public async Task<ServiceProviderInputContracts> FromMetadataAsync(MetadataImportInputContracts input, CancellationToken ct)
    {
        var info = codec.ReadMetadata(await MetadataXmlAsync(input, fetcher, ct), identityProvider: false);
        var format = info.NameIdFormats.Select(SamlUris.Parse).FirstOrDefault(f => f is not null and not NameIdFormat.Unspecified) ?? NameIdFormat.EmailAddress;
        return new ServiceProviderInputContracts(info.EntityId, [.. info.AssertionConsumerServices], info.SingleLogoutUrl, info.SingleLogoutBinding,
            [.. info.SigningCertificates], info.EncryptionCertificate, RequireSignedRequests: info.SignsRequests && info.SigningCertificates.Count > 0,
            SignResponse: true, SignAssertion: true, EncryptAssertion: false, format, null, AttributeProfile.Basic, 5, false, null);
    }

    public async Task DeleteForApplicationAsync(Guid applicationId, CancellationToken ct)
    {
        var sp = await db.ServiceProviders.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.ApplicationId == applicationId, ct);
        if (sp is null) return;
        db.Participations.RemoveRange(db.Participations.IgnoreQueryFilters().Where(p => p.ServiceProviderId == sp.Id));
        db.ServiceProviders.Remove(sp);
        await db.SaveChangesAsync(ct);
    }

    internal static async Task<string> MetadataXmlAsync(MetadataImportInputContracts input, IMetadataFetcherAbstractions fetcher, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(input.Xml)) return input.Xml;
        if (Uri.TryCreate(input.Url, UriKind.Absolute, out var url) && url.Scheme == Uri.UriSchemeHttps) return await fetcher.FetchAsync(url, ct);
        throw new DomainValidationExceptionDomain("Provide metadata XML or an HTTPS metadata URL.");
    }

    private void Apply(SamlServiceProvider sp, ServiceProviderInputContracts input)
    {
        sp.EntityId = input.EntityId.Trim();
        sp.AssertionConsumerServices = input.AssertionConsumerServices.Select(a => a with { Url = a.Url.Trim() }).ToList();
        sp.SingleLogoutUrl = string.IsNullOrWhiteSpace(input.SingleLogoutUrl) ? null : input.SingleLogoutUrl.Trim();
        sp.SingleLogoutBinding = input.SingleLogoutBinding;
        sp.SigningCertificates = input.SigningCertificates.Where(c => !string.IsNullOrWhiteSpace(c)).Select(certificates.Normalize).Distinct().ToList();
        sp.EncryptionCertificate = string.IsNullOrWhiteSpace(input.EncryptionCertificate) ? null : certificates.Normalize(input.EncryptionCertificate);
        sp.RequireSignedRequests = input.RequireSignedRequests;
        sp.SignResponse = input.SignResponse;
        sp.SignAssertion = input.SignAssertion;
        sp.EncryptAssertion = input.EncryptAssertion;
        sp.NameIdFormat = input.NameIdFormat;
        sp.NameIdClaim = string.IsNullOrWhiteSpace(input.NameIdClaim) ? (input.NameIdFormat == NameIdFormat.Persistent ? "sub" : "email") : input.NameIdClaim.Trim();
        sp.AttributeProfile = input.AttributeProfile;
        sp.AssertionLifetimeMinutes = input.AssertionLifetimeMinutes;
        sp.AllowIdpInitiated = input.AllowIdpInitiated;
        sp.DefaultRelayState = string.IsNullOrWhiteSpace(input.DefaultRelayState) ? null : input.DefaultRelayState;
        sp.UpdatedAt = time.GetUtcNow();
        sp.Validate();
    }

    private static ServiceProviderInputContracts ToInput(SamlServiceProvider sp) =>
        new(sp.EntityId, sp.AssertionConsumerServices, sp.SingleLogoutUrl, sp.SingleLogoutBinding, sp.SigningCertificates, sp.EncryptionCertificate,
            sp.RequireSignedRequests, sp.SignResponse, sp.SignAssertion, sp.EncryptAssertion, sp.NameIdFormat, sp.NameIdClaim, sp.AttributeProfile,
            sp.AssertionLifetimeMinutes, sp.AllowIdpInitiated, sp.DefaultRelayState);

    private IReadOnlyList<CertificateViewContracts> CertViews(SamlServiceProvider sp) =>
        sp.SigningCertificates.Concat(sp.EncryptionCertificate is null ? [] : [sp.EncryptionCertificate]).Distinct()
            .Select(c => new CertificateViewContracts(certificates.Thumbprint(c), certificates.NotAfter(c), true, c)).ToList();
}
