using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Application.Services;

namespace Nexid.Protocol.Saml.Application.Features.Admin.SamlSettings;

/// <summary>Handles <see cref="RotateSigningKeyCommandSamlSettings"/> (POST <c>/api/admin/saml/signing-key/rotate</c>: Rotate the tenant SAML signing key).</summary>
public sealed class RotateSigningKeyCommandHandlerSamlSettings(ITenantContextTenancy tc, SigningKeyService keys) : ICommandHandlerCqrs<RotateSigningKeyCommandSamlSettings, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(RotateSigningKeyCommandSamlSettings command, CancellationToken ct)
    {
        await keys.RotateAsync(tc.Require(), ct);
        return OutcomeCqrs.NoContent();
    }
}
