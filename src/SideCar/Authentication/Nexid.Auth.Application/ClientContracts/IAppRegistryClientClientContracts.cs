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
}
