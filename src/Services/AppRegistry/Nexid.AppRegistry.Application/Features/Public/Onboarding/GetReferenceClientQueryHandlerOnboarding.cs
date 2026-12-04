using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Nexid.AppRegistry.Application.Abstractions;
using Nexid.AppRegistry.Application.Contracts;
using Nexid.Auth;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.AppRegistry.Application.Features.Public.Onboarding;

/// <summary>Handles <see cref="GetReferenceClientQueryOnboarding"/> (GET <c>/api/onboarding/reference-client</c>: Get reference client).</summary>
public sealed class GetReferenceClientQueryHandlerOnboarding(ITenantContextTenancy tc, [FromKeyedServices(DataSourcesCqrs.Read)] IAppRegistryDbContextAbstractions db, IOptions<NexidOptions> options) : IQueryHandlerCqrs<GetReferenceClientQueryOnboarding, ReferenceClientResponseContracts>
{
    public async Task<ReferenceClientResponseContracts> HandleAsync(GetReferenceClientQueryOnboarding query, CancellationToken ct)
    {
        var tenant = tc.Require();
        var reference = await db.Apps.AsNoTracking().FirstOrDefaultAsync(a => a.IsReferenceApp && a.Enabled && a.ProtocolKey != null, ct)
                        ?? throw new NotFoundExceptionDomain("Reference app");
        var origin = options.Value.PublicOrigin.TrimEnd('/');
        return new ReferenceClientResponseContracts(tenant.Slug, reference.ProtocolKey!, origin, $"{origin}/reference/callback", $"{origin}/reference",
            "openid profile email roles groups offline_access");
    }
}
