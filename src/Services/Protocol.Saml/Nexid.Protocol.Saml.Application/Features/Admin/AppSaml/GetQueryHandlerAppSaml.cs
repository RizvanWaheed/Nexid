using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Application.Services;

namespace Nexid.Protocol.Saml.Application.Features.Admin.AppSaml;

/// <summary>Handles <see cref="GetQueryAppSaml"/> (GET <c>/api/admin/apps/{appId:guid}/saml</c>: Get SAML service provider settings).</summary>
public sealed class GetQueryHandlerAppSaml(ITenantContextTenancy tc, IOptions<NexidOptions> o, ServiceProviderAdminService svc) : IQueryHandlerCqrs<GetQueryAppSaml, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(GetQueryAppSaml query, CancellationToken ct)
    {
        var appId = query.AppId;
        return await svc.GetAsync(appId, SamlUrlsContracts.For(o.Value.PublicOriginUri, tc.Require().Slug), ct) is { } view ? OutcomeCqrs.Ok(view) : OutcomeCqrs.NotFound();
    }
}
