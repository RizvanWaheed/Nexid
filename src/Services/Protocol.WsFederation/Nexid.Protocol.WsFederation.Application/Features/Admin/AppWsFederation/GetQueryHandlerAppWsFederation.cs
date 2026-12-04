using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.WsFederation.Application.Contracts;
using Nexid.Protocol.WsFederation.Application.Services;

namespace Nexid.Protocol.WsFederation.Application.Features.Admin.AppWsFederation;

/// <summary>Handles <see cref="GetQueryAppWsFederation"/> (GET <c>/api/admin/apps/{appId:guid}/wsfed</c>: Get WS-Federation settings).</summary>
public sealed class GetQueryHandlerAppWsFederation(ITenantContextTenancy tc, IOptions<NexidOptions> o, RelyingPartyAdminService svc) : IQueryHandlerCqrs<GetQueryAppWsFederation, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(GetQueryAppWsFederation query, CancellationToken ct)
    {
        var appId = query.AppId;
        return await svc.GetAsync(appId, WsFedUrlsContracts.For(o.Value.PublicOriginUri, tc.Require().Slug), ct) is { } view ? OutcomeCqrs.Ok(view) : OutcomeCqrs.NotFound();
    }
}
