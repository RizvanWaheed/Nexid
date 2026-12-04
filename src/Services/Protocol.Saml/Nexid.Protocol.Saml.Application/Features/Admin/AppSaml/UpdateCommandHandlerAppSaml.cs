using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Application.Services;

namespace Nexid.Protocol.Saml.Application.Features.Admin.AppSaml;

/// <summary>Handles <see cref="UpdateCommandAppSaml"/> (PUT <c>/api/admin/apps/{appId:guid}/saml</c>: Update SAML of app).</summary>
public sealed class UpdateCommandHandlerAppSaml(ITenantContextTenancy tc, IOptions<NexidOptions> o, ServiceProviderAdminService svc) : ICommandHandlerCqrs<UpdateCommandAppSaml, ServiceProviderViewContracts>
{
    public Task<ServiceProviderViewContracts> HandleAsync(UpdateCommandAppSaml command, CancellationToken ct)
    {
        var appId = command.AppId;
        var input = command.Input;
        return svc.SaveAsync(appId, input, SamlUrlsContracts.For(o.Value.PublicOriginUri, tc.Require().Slug), ct);
    }
}
