using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.WsFederation.Application.Contracts;
using Nexid.Protocol.WsFederation.Application.Services;

namespace Nexid.Protocol.WsFederation.Application.Features.Admin.AppWsFederation;

/// <summary>Handles <see cref="UpdateCommandAppWsFederation"/> (PUT <c>/api/admin/apps/{appId:guid}/wsfed</c>: Update WS-Fed of app).</summary>
public sealed class UpdateCommandHandlerAppWsFederation(ITenantContextTenancy tc, IOptions<NexidOptions> o, RelyingPartyAdminService svc) : ICommandHandlerCqrs<UpdateCommandAppWsFederation, RelyingPartyViewContracts>
{
    public Task<RelyingPartyViewContracts> HandleAsync(UpdateCommandAppWsFederation command, CancellationToken ct)
    {
        var appId = command.AppId;
        var input = command.Input;
        return svc.SaveAsync(appId, input, WsFedUrlsContracts.For(o.Value.PublicOriginUri, tc.Require().Slug), ct);
    }
}
