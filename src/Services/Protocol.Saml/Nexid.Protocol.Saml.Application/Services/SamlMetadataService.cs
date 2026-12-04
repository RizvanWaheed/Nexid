using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Application.Abstractions;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Domain;

namespace Nexid.Protocol.Saml.Application.Services;

public sealed class SamlMetadataService(ISamlCodecAbstractions codec, SigningKeyService keys, TimeProvider time)
{
    public async Task<string> IdentityProviderAsync(TenantInfoTenancy tenant, SamlUrlsContracts urls, CancellationToken ct) =>
        codec.WriteMetadata(new SamlMetadataModelContracts(urls.IdpEntityId, true, urls.SsoUrl, null, urls.SloUrl, await keys.GetPublishedAsync(tenant, ct),
            [SamlUris.For(NameIdFormat.EmailAddress), SamlUris.For(NameIdFormat.Persistent), SamlUris.For(NameIdFormat.Transient), SamlUris.For(NameIdFormat.Unspecified)],
            time.GetUtcNow().AddDays(7)), await keys.GetActiveAsync(tenant, ct));

    public async Task<string> ServiceProviderAsync(TenantInfoTenancy tenant, SamlUrlsContracts urls, CancellationToken ct) =>
        codec.WriteMetadata(new SamlMetadataModelContracts(urls.SpEntityId, false, null, urls.AcsUrl, urls.SloUrl, await keys.GetPublishedAsync(tenant, ct),
            [SamlUris.For(NameIdFormat.EmailAddress), SamlUris.For(NameIdFormat.Persistent)], time.GetUtcNow().AddDays(7)), await keys.GetActiveAsync(tenant, ct));
}
