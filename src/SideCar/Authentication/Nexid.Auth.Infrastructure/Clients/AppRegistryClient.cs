using Nexid.Auth.Contracts;
using Nexid.Auth.Http;
using Nexid.Auth.SharedKernel;

namespace Nexid.Auth.Clients;

public sealed class AppRegistryClient(HttpClient http) : ServiceClientBaseHttp(http, ServiceNames.AppRegistry), IAppRegistryClientClientContracts
{
    public Task<ApplicationInfoDtoContracts?> GetAsync(Guid applicationId, CancellationToken ct = default) =>
        GetAsync<ApplicationInfoDtoContracts>($"internal/applications/{applicationId}", ct);

    public Task<ApplicationInfoDtoContracts?> GetByProtocolKeyAsync(AppProtocolDomain protocol, string key, CancellationToken ct = default) =>
        GetAsync<ApplicationInfoDtoContracts>($"internal/applications/by-key/{protocol}/{Uri.EscapeDataString(key)}", ct);

    public async Task<AppPolicyDecisionContracts> DecideAsync(Guid applicationId, AppPolicyRequestContracts request, CancellationToken ct = default) =>
        (await PostAsync<AppPolicyDecisionContracts>($"internal/applications/{applicationId}/decide", request, ct))!;

    public Task SetProtocolKeyAsync(Guid applicationId, SetProtocolKeyRequestContracts request, CancellationToken ct = default) =>
        PostAsync($"internal/applications/{applicationId}/protocol-key", request, ct);

    public Task<ReferenceAppDtoContracts?> GetReferenceAppAsync(CancellationToken ct = default) =>
        GetAsync<ReferenceAppDtoContracts>("internal/applications/reference", ct);

    public async Task<ReferenceAppDtoContracts> CreateReferenceAppAsync(CreateReferenceAppRequestContracts request, CancellationToken ct = default) =>
        (await PostAsync<ReferenceAppDtoContracts>("internal/applications/reference", request, ct, request.TenantId))!;

    public async Task<CountDtoContracts> GetApplicationCountsAsync(CancellationToken ct = default) =>
        await GetAsync<CountDtoContracts>("internal/reports/applications", ct) ?? new CountDtoContracts(0);

    public async Task<CountDtoContracts> GetMfaApplicationCountAsync(CancellationToken ct = default) =>
        await GetAsync<CountDtoContracts>("internal/reports/applications-mfa", ct) ?? new CountDtoContracts(0);

    public async Task<DynamicAppDtoContracts> CreateDynamicAppAsync(CreateDynamicAppRequestContracts request, CancellationToken ct = default) =>
        (await PostAsync<DynamicAppDtoContracts>("internal/applications/dynamic", request, ct, request.TenantId))!;

    public Task UpdateDynamicAppAsync(Guid applicationId, Guid tenantId, UpdateDynamicAppRequestContracts request, CancellationToken ct = default) =>
        PutAsync($"internal/applications/{applicationId}/dynamic", request, ct, tenantId);

    public Task DeleteDynamicAppAsync(Guid applicationId, Guid tenantId, CancellationToken ct = default) =>
        DeleteAsync($"internal/applications/{applicationId}/dynamic", ct, tenantId);
}
