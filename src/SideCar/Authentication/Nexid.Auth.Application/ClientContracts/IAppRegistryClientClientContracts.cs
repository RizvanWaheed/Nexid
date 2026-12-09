using Nexid.Auth.Contracts;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Clients;

/// <summary>App Registry: protocol-neutral application catalogue and the sign-in policy decision point.</summary>
[WireName("IAppRegistryClient")]
public interface IAppRegistryClientClientContracts
{
    Task<ApplicationInfoDtoContracts?> GetAsync(Guid applicationId, CancellationToken ct = default);
    Task<ApplicationInfoDtoContracts?> GetByProtocolKeyAsync(AppProtocolDomain protocol, string key, CancellationToken ct = default);
    Task<AppPolicyDecisionContracts> DecideAsync(Guid applicationId, AppPolicyRequestContracts request, CancellationToken ct = default);
    Task SetProtocolKeyAsync(Guid applicationId, SetProtocolKeyRequestContracts request, CancellationToken ct = default);
    Task<ReferenceAppDtoContracts?> GetReferenceAppAsync(CancellationToken ct = default);
    Task<ReferenceAppDtoContracts> CreateReferenceAppAsync(CreateReferenceAppRequestContracts request, CancellationToken ct = default);
    Task<CountDtoContracts> GetApplicationCountsAsync(CancellationToken ct = default);
    Task<CountDtoContracts> GetMfaApplicationCountAsync(CancellationToken ct = default);
    /// <summary>Creates the application of a self-registered (RFC 7591) or metadata-document (CIMD) client.</summary>
    Task<DynamicAppDtoContracts> CreateDynamicAppAsync(CreateDynamicAppRequestContracts request, CancellationToken ct = default);
    Task UpdateDynamicAppAsync(Guid applicationId, Guid tenantId, UpdateDynamicAppRequestContracts request, CancellationToken ct = default);
    /// <summary>Deletes a self-registered application (and so its client, through ApplicationDeleted). Admin-created applications are refused.</summary>
    Task DeleteDynamicAppAsync(Guid applicationId, Guid tenantId, CancellationToken ct = default);
}
