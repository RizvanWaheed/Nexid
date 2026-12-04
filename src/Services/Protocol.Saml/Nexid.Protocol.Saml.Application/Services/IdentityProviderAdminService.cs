using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Application.Abstractions;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Domain;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.Saml.Application.Services;

/// <summary>Upstream SAML identity providers of a tenant (enterprise federation).</summary>
public sealed class IdentityProviderAdminService(ISamlDbContextAbstractions db, ISamlCodecAbstractions codec, ICertificateFactoryAbstractions certificates, IMetadataFetcherAbstractions fetcher,
    IDirectoryClientClientContracts directory, ITenantContextTenancy tenantContext, IAuditPublisherAuditing audit)
{
    public async Task<IReadOnlyList<IdentityProviderViewContracts>> ListAsync(SamlUrlsContracts urls, CancellationToken ct) =>
        (await db.IdentityProviders.AsNoTracking().OrderBy(i => i.DisplayName).ToListAsync(ct)).Select(i => View(i, urls)).ToList();

    public async Task<IdentityProviderViewContracts> GetAsync(Guid id, SamlUrlsContracts urls, CancellationToken ct) => View(await LoadAsync(id, ct), urls);

    public async Task<IdentityProviderViewContracts> CreateAsync(IdentityProviderInputContracts input, SamlUrlsContracts urls, CancellationToken ct)
    {
        tenantContext.Require().EnsureFeature(PlanFeatureDomain.FederationConnectors);
        var idp = new SamlIdentityProvider
        {
            TenantId = tenantContext.Require().Id, DisplayName = input.DisplayName, EntityId = input.EntityId, SingleSignOnUrl = input.SingleSignOnUrl,
        };
        await ApplyAsync(idp, input, ct);
        db.IdentityProviders.Add(idp);
        audit.Enqueue(new AuditEntryAuditing("admin.saml_idp.created") { TargetType = "saml_idp", TargetId = idp.Id.ToString(), Data = new { idp.DisplayName, idp.EntityId } });
        await db.SaveChangesAsync(ct);
        return View(idp, urls);
    }

    public async Task<IdentityProviderViewContracts> UpdateAsync(Guid id, IdentityProviderInputContracts input, SamlUrlsContracts urls, CancellationToken ct)
    {
        var idp = await LoadAsync(id, ct);
        await ApplyAsync(idp, input, ct);
        audit.Enqueue(new AuditEntryAuditing("admin.saml_idp.updated")
        {
            TargetType = "saml_idp", TargetId = idp.Id.ToString(), Data = new { idp.DisplayName, idp.EntityId, idp.Enabled, idp.AutoProvision, idp.AutoLinkByEmail },
        });
        await db.SaveChangesAsync(ct);
        return View(idp, urls);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var idp = await LoadAsync(id, ct);
        db.Links.RemoveRange(db.Links.Where(l => l.IdentityProviderId == id));
        db.IdentityProviders.Remove(idp);
        audit.Enqueue(new AuditEntryAuditing("admin.saml_idp.deleted") { TargetType = "saml_idp", TargetId = id.ToString(), Data = new { idp.DisplayName } });
        await db.SaveChangesAsync(ct);
    }

    public async Task<IdentityProviderInputContracts> FromMetadataAsync(MetadataImportInputContracts input, CancellationToken ct)
    {
        var info = codec.ReadMetadata(await ServiceProviderAdminService.MetadataXmlAsync(input, fetcher, ct), identityProvider: true);
        if (info.SingleSignOnUrl is null) throw new DomainValidationExceptionDomain("The metadata has no SingleSignOnService with a supported binding.");
        return new IdentityProviderInputContracts(info.EntityId, info.EntityId, info.SingleSignOnUrl, info.SingleSignOnBinding, [.. info.SigningCertificates],
            SignAuthnRequests: true, RequireSignedAssertions: true, NameIdFormat.Unspecified,
            SamlAttributeMap.CreateDefault(), AutoProvision: false, AutoLinkByEmail: false, null, ShowOnLoginPage: true, Enabled: true, 120);
    }

    public async Task<IReadOnlyList<LoginOptionViewContracts>> LoginOptionsAsync(CancellationToken ct)
    {
        var tenant = tenantContext.Require();
        if (!tenant.Limits.Allows(PlanFeatureDomain.FederationConnectors)) return [];
        return await db.IdentityProviders.AsNoTracking().Where(i => i.Enabled && i.ShowOnLoginPage).OrderBy(i => i.DisplayName)
            .Select(i => new LoginOptionViewContracts(i.Id, i.DisplayName)).ToListAsync(ct);
    }

    private async Task ApplyAsync(SamlIdentityProvider idp, IdentityProviderInputContracts input, CancellationToken ct)
    {
        idp.DisplayName = input.DisplayName.Trim();
        idp.EntityId = input.EntityId.Trim();
        idp.SingleSignOnUrl = input.SingleSignOnUrl.Trim();
        idp.SingleSignOnBinding = input.SingleSignOnBinding;
        idp.SigningCertificates = input.SigningCertificates.Where(c => !string.IsNullOrWhiteSpace(c)).Select(certificates.Normalize).Distinct().ToList();
        idp.SignAuthnRequests = input.SignAuthnRequests;
        idp.RequireSignedAssertions = input.RequireSignedAssertions;
        idp.RequestedNameIdFormat = input.RequestedNameIdFormat;
        idp.AttributeMap = input.AttributeMap ?? SamlAttributeMap.CreateDefault();
        idp.AutoProvision = input.AutoProvision;
        idp.AutoLinkByEmail = input.AutoLinkByEmail;
        idp.ShowOnLoginPage = input.ShowOnLoginPage;
        idp.Enabled = input.Enabled;
        idp.ClockSkewSeconds = input.ClockSkewSeconds;
        if (input.DefaultGroupId is Guid groupId && (await directory.GetExistingGroupIdsAsync([groupId], ct)).Count == 0)
            throw new DomainValidationExceptionDomain("The default group does not exist.");
        idp.DefaultGroupId = input.DefaultGroupId;
        idp.Validate();
        if (await db.IdentityProviders.AnyAsync(i => i.Id != idp.Id && i.EntityId == idp.EntityId, ct))
            throw new ConflictExceptionDomain($"An identity provider with entity id '{idp.EntityId}' already exists.");
    }

    private async Task<SamlIdentityProvider> LoadAsync(Guid id, CancellationToken ct) =>
        await db.IdentityProviders.FirstOrDefaultAsync(i => i.Id == id, ct) ?? throw new NotFoundExceptionDomain("Identity provider");

    private IdentityProviderViewContracts View(SamlIdentityProvider i, SamlUrlsContracts urls) => new(i.Id,
        new IdentityProviderInputContracts(i.DisplayName, i.EntityId, i.SingleSignOnUrl, i.SingleSignOnBinding, i.SigningCertificates, i.SignAuthnRequests,
            i.RequireSignedAssertions, i.RequestedNameIdFormat, i.AttributeMap, i.AutoProvision, i.AutoLinkByEmail, i.DefaultGroupId, i.ShowOnLoginPage, i.Enabled,
            i.ClockSkewSeconds),
        i.SigningCertificates.Select(c => new CertificateViewContracts(certificates.Thumbprint(c), certificates.NotAfter(c), true, c)).ToList(),
        urls.SpEntityId, urls.AcsUrl, urls.SpEntityId, i.CreatedAt);
}
