using Microsoft.Extensions.DependencyInjection;
using Nexid.AppRegistry.Application.Abstractions;
using Nexid.AppRegistry.Application.Contracts;
using Nexid.Common.Cqrs;
using static Nexid.AppRegistry.Application.Features.Admin.AdminApplicationSupportAdmin;

namespace Nexid.AppRegistry.Application.Features.Admin.Apps;

/// <summary>Handles <see cref="GetByIdQueryApps"/> (GET <c>/api/admin/apps/{id:guid}</c>: Get application).</summary>
public sealed class GetByIdQueryHandlerApps([FromKeyedServices(DataSourcesCqrs.Read)] IAppRegistryDbContextAbstractions db) : IQueryHandlerCqrs<GetByIdQueryApps, AppDetailViewContracts>
{
    public async Task<AppDetailViewContracts> HandleAsync(GetByIdQueryApps query, CancellationToken ct)
    {
        var id = query.Id;
        var a = await Load(db, id, ct, tracking: false);
        return new AppDetailViewContracts(a.Id, a.DisplayName, a.Description, a.LogoUrl, a.Protocol, a.ProtocolKey, a.OwnerUserId, a.MfaPolicy, a.MfaGroupIds,
            a.AllowedLoginMethods, a.RequireAssignment, a.ClaimMappings, a.IsReferenceApp, a.Enabled, a.CreatedAt,
            a.RequireConsent, a.PrivacyPolicyUrl, a.TermsUrl, a.Source);
    }
}
